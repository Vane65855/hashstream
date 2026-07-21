CREATE USER IF NOT EXISTS 'hashstream_app'@'%' IDENTIFIED BY 'app_dev_pw';
GRANT SELECT, INSERT, UPDATE, DELETE ON hashstream.* TO 'hashstream_app'@'%';

CREATE USER IF NOT EXISTS 'hashstream_migrations'@'%' IDENTIFIED BY 'migrations_dev_pw';
GRANT ALL PRIVILEGES ON hashstream.* TO 'hashstream_migrations'@'%';

FLUSH PRIVILEGES;
