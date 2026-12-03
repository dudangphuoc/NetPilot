-- copilot:query InsertSnapshots :exec
INSERT INTO tasks_quality.snapshots (workspace_id, person_id, month, metric, value, sample, computed_at)
SELECT @workspace_id, s.person_id, @month, s.metric, s.value, s.sample, @computed_at
FROM unnest(@person_ids::uuid[], @metrics::text[], @values::numeric[], @samples::integer[]) AS s(person_id, metric, value, sample);
