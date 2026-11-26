# Copilot Postgres (C-31): pgvector (vectors) + Apache AGE (knowledge graph, Cypher) in one database.
FROM pgvector/pgvector:pg17 AS build
RUN apt-get update && apt-get install -y --no-install-recommends build-essential git flex bison ca-certificates postgresql-server-dev-17 \
 && git clone --depth 1 --branch PG17/v1.6.0-rc0 https://github.com/apache/age.git /age \
 && cd /age && make -j2 && make install DESTDIR=/out

FROM pgvector/pgvector:pg17
COPY --from=build /out/ /
