-- The data-flow view (OpsService.GetFlowStats, every 5 s) counts recent events by type; without this index each poll
-- scans the whole event log.
CREATE INDEX events_type_at ON runs.events (type, at);
