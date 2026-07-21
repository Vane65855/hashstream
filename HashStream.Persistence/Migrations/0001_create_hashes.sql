CREATE TABLE hashes (
  id    BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
  date  DATE NOT NULL,
  sha1  BINARY(20) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY ux_hashes_sha1 (sha1),
  KEY ix_hashes_date (date)
) ENGINE=InnoDB;
