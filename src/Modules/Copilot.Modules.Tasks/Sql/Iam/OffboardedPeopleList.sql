-- copilot:query OffboardedPeopleList :many
-- copilot:no-workspace accounts marked offboarded, with the name history keeps showing (plan 13 D19, D22).
SELECT id, name FROM iam.users WHERE status = 'offboarded' ORDER BY name LIMIT 5000;
