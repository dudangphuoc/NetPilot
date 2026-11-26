-- Profile (Chatbox): display preferences and personal instructions the dynamic expert reads ({{profile.*}}, C-29).
ALTER TABLE iam.users
    ADD COLUMN language       text NOT NULL DEFAULT 'vi' CHECK (language IN ('vi', 'en')),
    ADD COLUMN timezone       text NOT NULL DEFAULT 'Asia/Ho_Chi_Minh' CHECK (length(timezone) BETWEEN 1 AND 64),
    ADD COLUMN job_title      text NOT NULL DEFAULT '' CHECK (length(job_title) <= 120),
    ADD COLUMN instructions   text NOT NULL DEFAULT '' CHECK (length(instructions) <= 4000),
    ADD COLUMN avatar_file_id uuid;
