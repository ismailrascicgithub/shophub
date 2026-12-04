#!/bin/sh

set -eu

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"

create_database() {
    database="$1"
    login="$2"
    password="$3"

    if [ -z "$password" ]; then
        echo "Password missing for $login"
        exit 1
    fi

    case "$password" in
        *[!a-zA-Z0-9!_@#%.-]*)
            echo "Unsupported password characters for $login"
            exit 1
            ;;
    esac

    echo "Initializing database: $database"

    "$SQLCMD" \
        -S sqlserver \
        -U sa \
        -P "$SQL_SERVER_PASSWORD" \
        -C \
        -b <<SQL

IF DB_ID(N'$database') IS NULL
BEGIN
    CREATE DATABASE [$database];
END;
GO

IF SUSER_ID(N'$login') IS NULL
BEGIN
    CREATE LOGIN [$login]
        WITH PASSWORD = N'$password',
        CHECK_POLICY = ON;
END
ELSE
BEGIN
    ALTER LOGIN [$login]
        WITH PASSWORD = N'$password';
END;
GO

USE [$database];
GO

IF USER_ID(N'$login') IS NULL
BEGIN
    CREATE USER [$login]
        FOR LOGIN [$login];
END;
GO

IF IS_ROLEMEMBER(N'db_owner', N'$login') <> 1
BEGIN
    ALTER ROLE [db_owner]
        ADD MEMBER [$login];
END;
GO

SQL

    echo "Database $database is ready."
}

create_database \
    IdentityDb \
    identity_user \
    "$IDENTITY_DB_PASSWORD"

create_database \
    CatalogDb \
    catalog_user \
    "$CATALOG_DB_PASSWORD"

create_database \
    BasketDb \
    basket_user \
    "$BASKET_DB_PASSWORD"

create_database \
    InventoryDb \
    inventory_user \
    "$INVENTORY_DB_PASSWORD"

create_database \
    OrderDb \
    order_user \
    "$ORDER_DB_PASSWORD"

create_database \
    PaymentDb \
    payment_user \
    "$PAYMENT_DB_PASSWORD"

echo "All ShopHub databases initialized successfully."