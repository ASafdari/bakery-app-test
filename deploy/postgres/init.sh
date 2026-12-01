#!/bin/sh
# Runs once, on an empty data directory. Creates one database per owner and a role per app.
set -eu
psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" \
  -v keycloak_pw="$KEYCLOAK_DB_PASSWORD" -v migrator_pw="$BAKERY_MIGRATOR_PASSWORD" \
  -v api_pw="$BAKERY_API_PASSWORD" -v web_pw="$BAKERY_WEB_PASSWORD" <<'SQL'
CREATE ROLE keycloak LOGIN PASSWORD :'keycloak_pw';
CREATE DATABASE keycloak OWNER keycloak;

CREATE ROLE bakery_migrator LOGIN PASSWORD :'migrator_pw';
CREATE ROLE bakery_api LOGIN PASSWORD :'api_pw';
CREATE ROLE bakery_web LOGIN PASSWORD :'web_pw';
CREATE DATABASE bakery OWNER bakery_migrator;
REVOKE ALL ON DATABASE bakery FROM PUBLIC;
GRANT CONNECT ON DATABASE bakery TO bakery_api, bakery_web;
SQL
