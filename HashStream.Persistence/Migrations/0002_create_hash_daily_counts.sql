CREATE TABLE hash_daily_counts (
  date   DATE NOT NULL,
  count  BIGINT UNSIGNED NOT NULL,
  PRIMARY KEY (date)
) ENGINE=InnoDB;
