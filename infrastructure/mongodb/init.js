db = db.getSiblingDB("clinic_saas_cms_dev");

db.createCollection("tenant_cms_placeholders");
db.tenant_cms_placeholders.createIndex({ tenant_id: 1, type: 1 });
db.tenant_cms_placeholders.createIndex({ tenant_id: 1, updated_at: -1 });

db.createCollection("website_settings");
db.website_settings.createIndex({ tenant_id: 1 }, { unique: true });
db.website_settings.createIndex({ tenant_id: 1, updated_at_utc: -1 });

db.createCollection("website_sliders");
db.website_sliders.createIndex({ tenant_id: 1, order: 1 });
db.website_sliders.createIndex({ tenant_id: 1, slide_id: 1 }, { unique: true });

db.createCollection("website_pages");
db.website_pages.createIndex({ tenant_id: 1, page_key: 1 }, { unique: true });
db.website_pages.createIndex({ tenant_id: 1, last_modified_at_utc: -1 });

db.createCollection("website_publish_history");
db.website_publish_history.createIndex({ tenant_id: 1, published_at_utc: -1 });
db.website_publish_history.createIndex({ tenant_id: 1, version: 1 }, { unique: true });
