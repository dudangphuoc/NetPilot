-- Files (FIX-12): content may live in an object store (S3 / MinIO, Files:Store = s3). The row then keeps the metadata
-- and the object key; rows written before keep their bytes in `content` and stay readable whatever the driver.
ALTER TABLE files.files ALTER COLUMN content DROP NOT NULL;
ALTER TABLE files.files ADD COLUMN blob_key text;
ALTER TABLE files.files ADD CONSTRAINT files_content_or_blob CHECK (content IS NOT NULL OR blob_key IS NOT NULL);
