-- Knowledge stage 1 (C-53): chunks move to knowledge.chunk_vectors (hash partitions by workspace, halfvec, text_hash for
-- embedding reuse); the entity graph moves from the AGE graph "kgraph" to plain tables partitioned by workspace.
-- knowledge.chunks is emptied and kgraph is left in place; no code reads or writes them any more.
CREATE EXTENSION IF NOT EXISTS pg_trgm;

CREATE TABLE knowledge.chunk_vectors (
    id            uuid           NOT NULL,
    source_id     uuid           NOT NULL REFERENCES knowledge.sources (id) ON DELETE CASCADE,
    workspace_id  uuid           NOT NULL,
    thread_id     uuid,
    owner_user_id uuid,
    instance_wide boolean        NOT NULL DEFAULT false,
    ordinal       integer        NOT NULL,
    text          text           NOT NULL,
    text_hash     text           NOT NULL,
    embedding     halfvec(1024)  NOT NULL,
    created_at    timestamptz    NOT NULL,
    PRIMARY KEY (workspace_id, id)
) PARTITION BY HASH (workspace_id);

CREATE TABLE knowledge.entities (
    workspace_id uuid        NOT NULL,
    id           uuid        NOT NULL,
    key          text        NOT NULL,
    name         text        NOT NULL,
    type         text        NOT NULL,
    created_at   timestamptz NOT NULL,
    updated_at   timestamptz NOT NULL,
    PRIMARY KEY (workspace_id, id),
    UNIQUE (workspace_id, key)
) PARTITION BY HASH (workspace_id);

CREATE TABLE knowledge.entity_sources (
    workspace_id uuid NOT NULL,
    entity_id    uuid NOT NULL,
    source_id    uuid NOT NULL,
    PRIMARY KEY (workspace_id, entity_id, source_id)
) PARTITION BY HASH (workspace_id);

CREATE TABLE knowledge.relations (
    workspace_id uuid NOT NULL,
    from_id      uuid NOT NULL,
    to_id        uuid NOT NULL,
    type         text NOT NULL,
    source_id    uuid NOT NULL,
    PRIMARY KEY (workspace_id, from_id, to_id, type, source_id)
) PARTITION BY HASH (workspace_id);

DO $parts$
BEGIN
  FOR i IN 0..31 LOOP
    EXECUTE format('CREATE TABLE knowledge.chunk_vectors_p%s PARTITION OF knowledge.chunk_vectors FOR VALUES WITH (MODULUS 32, REMAINDER %s)',
                   lpad(i::text, 2, '0'), i);
  END LOOP;
  FOR i IN 0..15 LOOP
    EXECUTE format('CREATE TABLE knowledge.entities_p%s PARTITION OF knowledge.entities FOR VALUES WITH (MODULUS 16, REMAINDER %s)',
                   lpad(i::text, 2, '0'), i);
    EXECUTE format('CREATE TABLE knowledge.entity_sources_p%s PARTITION OF knowledge.entity_sources FOR VALUES WITH (MODULUS 16, REMAINDER %s)',
                   lpad(i::text, 2, '0'), i);
    EXECUTE format('CREATE TABLE knowledge.relations_p%s PARTITION OF knowledge.relations FOR VALUES WITH (MODULUS 16, REMAINDER %s)',
                   lpad(i::text, 2, '0'), i);
  END LOOP;
END $parts$;

INSERT INTO knowledge.chunk_vectors (id, source_id, workspace_id, thread_id, owner_user_id, instance_wide, ordinal, text, text_hash, embedding, created_at)
SELECT id, source_id, workspace_id, thread_id, owner_user_id, instance_wide, ordinal, text, encode(sha256(convert_to(text, 'UTF8')), 'hex'),
       embedding::halfvec, created_at
FROM knowledge.chunks;
TRUNCATE knowledge.chunks;

CREATE INDEX chunk_vectors_embedding ON knowledge.chunk_vectors USING hnsw (embedding halfvec_cosine_ops);
CREATE INDEX chunk_vectors_source ON knowledge.chunk_vectors (workspace_id, source_id, ordinal);
CREATE INDEX chunk_vectors_hash ON knowledge.chunk_vectors (workspace_id, text_hash);
CREATE INDEX chunk_vectors_scope ON knowledge.chunk_vectors (workspace_id, owner_user_id, thread_id);
CREATE INDEX chunk_vectors_instance ON knowledge.chunk_vectors (id) WHERE instance_wide;

-- content_hash: sha256 of the chunk text_hash values joined by '\n' in chunk order ('' = not processed since this column).
ALTER TABLE knowledge.sources ADD COLUMN content_hash text NOT NULL DEFAULT '';
CREATE INDEX sources_processing ON knowledge.sources (workspace_id) WHERE status = 'processing';
UPDATE knowledge.sources s SET content_hash = h.hash
FROM (SELECT source_id, encode(sha256(convert_to(string_agg(text_hash, E'\n' ORDER BY ordinal), 'UTF8')), 'hex') AS hash
      FROM knowledge.chunk_vectors GROUP BY source_id) h
WHERE h.source_id = s.id;

CREATE INDEX entity_sources_source ON knowledge.entity_sources (workspace_id, source_id);
CREATE INDEX relations_to ON knowledge.relations (workspace_id, to_id);
CREATE INDEX relations_source ON knowledge.relations (workspace_id, source_id);
CREATE INDEX entities_key_trgm ON knowledge.entities USING gin (key gin_trgm_ops);

-- Copy the AGE graph: entities whose ws is a uuid, relations joined on (ws, key) whose source is a live source of that
-- workspace; entity_sources come from both ends of each copied relation. Entities without a copied relation are left
-- out (their source is unknown); reprocessing the source extracts them again.
DO $graph$
DECLARE
  previous text := current_setting('search_path');
BEGIN
  IF NOT EXISTS (SELECT 1 FROM ag_catalog.ag_graph WHERE name = 'kgraph') THEN
    RETURN;
  END IF;
  PERFORM set_config('search_path', 'ag_catalog, ' || previous, true);
  CREATE TEMP TABLE kg_entity (ws uuid, key text, name text, type text) ON COMMIT DROP;
  CREATE TEMP TABLE kg_relation (ws uuid, from_key text, to_key text, type text, source_id uuid) ON COMMIT DROP;
  IF EXISTS (SELECT 1 FROM ag_catalog.ag_label l JOIN ag_catalog.ag_graph g ON g.graphid = l.graph WHERE g.name = 'kgraph' AND l.name = 'Entity') THEN
    INSERT INTO kg_entity
    SELECT DISTINCT ON (x.ws, x.key) x.ws::uuid, x.key, coalesce(x.name, x.key), coalesce(nullif(x.type, ''), 'other')
    FROM (SELECT ag_catalog.agtype_to_json(ws)::jsonb #>> '{}' AS ws, ag_catalog.agtype_to_json(key)::jsonb #>> '{}' AS key, ag_catalog.agtype_to_json(name)::jsonb #>> '{}' AS name,
                 ag_catalog.agtype_to_json(type)::jsonb #>> '{}' AS type
          FROM ag_catalog.cypher('kgraph', $cy$ MATCH (e:Entity) RETURN e.ws, e.key, e.name, e.type $cy$)
               AS (ws ag_catalog.agtype, key ag_catalog.agtype, name ag_catalog.agtype, type ag_catalog.agtype)) x
    WHERE x.ws ~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' AND coalesce(x.key, '') <> ''
    ORDER BY x.ws, x.key;
  END IF;
  IF EXISTS (SELECT 1 FROM ag_catalog.ag_label l JOIN ag_catalog.ag_graph g ON g.graphid = l.graph WHERE g.name = 'kgraph' AND l.name = 'REL') THEN
    INSERT INTO kg_relation
    SELECT DISTINCT x.ws::uuid, x.from_key, x.to_key, x.type, x.source::uuid
    FROM (SELECT ag_catalog.agtype_to_json(ws)::jsonb #>> '{}' AS ws, ag_catalog.agtype_to_json(a)::jsonb #>> '{}' AS from_key, ag_catalog.agtype_to_json(b)::jsonb #>> '{}' AS to_key,
                 ag_catalog.agtype_to_json(type)::jsonb #>> '{}' AS type, ag_catalog.agtype_to_json(source)::jsonb #>> '{}' AS source
          FROM ag_catalog.cypher('kgraph', $cy$ MATCH (a:Entity)-[r:REL]->(b:Entity) RETURN a.ws, a.key, b.key, r.type, r.source $cy$)
               AS (ws ag_catalog.agtype, a ag_catalog.agtype, b ag_catalog.agtype, type ag_catalog.agtype, source ag_catalog.agtype)) x
    WHERE x.ws ~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
      AND x.source ~* '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'
      AND coalesce(x.type, '') <> '';
  END IF;
  PERFORM set_config('search_path', previous, true);

  DELETE FROM kg_relation r
  WHERE NOT EXISTS (SELECT 1 FROM knowledge.sources s WHERE s.id = r.source_id AND s.workspace_id = r.ws AND s.deleted_at IS NULL)
     OR NOT EXISTS (SELECT 1 FROM kg_entity e WHERE e.ws = r.ws AND e.key = r.from_key)
     OR NOT EXISTS (SELECT 1 FROM kg_entity e WHERE e.ws = r.ws AND e.key = r.to_key);

  INSERT INTO knowledge.entities (workspace_id, id, key, name, type, created_at, updated_at)
  SELECT e.ws, gen_random_uuid(), e.key, e.name, e.type, now(), now()
  FROM kg_entity e
  WHERE EXISTS (SELECT 1 FROM kg_relation r WHERE r.ws = e.ws AND (r.from_key = e.key OR r.to_key = e.key))
  ON CONFLICT (workspace_id, key) DO NOTHING;

  INSERT INTO knowledge.relations (workspace_id, from_id, to_id, type, source_id)
  SELECT r.ws, f.id, t.id, r.type, r.source_id
  FROM kg_relation r
  JOIN knowledge.entities f ON f.workspace_id = r.ws AND f.key = r.from_key
  JOIN knowledge.entities t ON t.workspace_id = r.ws AND t.key = r.to_key
  ON CONFLICT DO NOTHING;

  INSERT INTO knowledge.entity_sources (workspace_id, entity_id, source_id)
  SELECT workspace_id, from_id, source_id FROM knowledge.relations
  UNION SELECT workspace_id, to_id, source_id FROM knowledge.relations
  ON CONFLICT DO NOTHING;
END $graph$;
