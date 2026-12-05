-- Pre-release: this remains the single initial migration. Never reset existing data automatically.
CREATE TABLE IF NOT EXISTS image_objects (
    object_key varchar(36) PRIMARY KEY,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS templates (
    id uuid PRIMARY KEY,
    name varchar(120) NOT NULL,
    object_key varchar(36) NOT NULL REFERENCES image_objects(object_key),
    width integer NOT NULL CHECK (width > 0),
    height integer NOT NULL CHECK (height > 0),
    updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS text_zones (
    template_id uuid NOT NULL REFERENCES templates(id) ON DELETE CASCADE,
    ordinal integer NOT NULL CHECK (ordinal >= 0),
    label varchar(60) NOT NULL,
    x double precision NOT NULL CHECK (x >= 0 AND x < 1),
    y double precision NOT NULL CHECK (y >= 0 AND y < 1),
    width double precision NOT NULL CHECK (width >= 0.02 AND x + width <= 1.000001),
    height double precision NOT NULL CHECK (height >= 0.02 AND y + height <= 1.000001),
    PRIMARY KEY (template_id, ordinal)
);
CREATE INDEX IF NOT EXISTS ix_templates_updated ON templates(updated_at DESC, id);
