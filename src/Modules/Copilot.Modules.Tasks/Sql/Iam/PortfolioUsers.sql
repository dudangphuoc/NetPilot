-- copilot:query PortfolioUsers :many
-- copilot:no-workspace email, name and status (active, pending, offboarded) of the people in the overview member list (plan 13 D29).
SELECT id, email, name, status FROM iam.users WHERE id = ANY(@ids);
