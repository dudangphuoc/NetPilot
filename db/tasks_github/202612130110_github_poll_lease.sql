-- One poller per global connection: a worker that claims a repo of a bound workspace also leases the connection
-- (poll_lease_id, poll_locked_at); other workers (another node, or a host sharing the database) skip every repo of that
-- connection until the lease is released or older than 10 minutes.
ALTER TABLE tasks_github.global_connections ADD COLUMN poll_locked_at timestamptz;
ALTER TABLE tasks_github.global_connections ADD COLUMN poll_lease_id uuid;
