-- copilot:query MarkKnowledgePushed :exec
-- Records the revision of each entry that went into the pushed document; an edit committed meanwhile keeps it pending.
UPDATE tasks_history.entries e SET knowledge_revision = v.revision
FROM unnest(@ids::uuid[], @revisions::int[]) AS v(id, revision)
WHERE e.workspace_id = @workspace_id AND e.id = v.id AND COALESCE(e.knowledge_revision, 0) <> v.revision;
