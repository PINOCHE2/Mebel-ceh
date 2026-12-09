-- ============================================================
--  Информационная система «Мебельный цех»
--  СУБД: PostgreSQL 16+
--  Файл: 01_schema.sql — таблицы, ограничения, индексы, триггеры
--  Кодировка: UTF-8
-- ============================================================

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- ---------- Пользователи ----------
CREATE TABLE users (
    user_id       integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name     varchar(120) NOT NULL,
    login         varchar(50)  NOT NULL UNIQUE,
    password_hash text         NOT NULL,
    role          varchar(10)  NOT NULL
        CHECK (role IN ('admin', 'manager', 'master'))
);

COMMENT ON COLUMN users.password_hash IS 'Хеш пароля (pgcrypto, bcrypt)';

-- ---------- Клиенты ----------
CREATE TABLE clients (
    client_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name      varchar(150) NOT NULL,
    phone     varchar(20)  NOT NULL UNIQUE,
    email     varchar(100),
    address   varchar(250)
);

-- ---------- Изделия ----------
CREATE TABLE products (
    product_id  integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name        varchar(120) NOT NULL,
    category    varchar(60)  NOT NULL,
    base_price  numeric(12, 2) NOT NULL CHECK (base_price >= 0),
    labor_hours numeric(6, 2)  NOT NULL DEFAULT 0 CHECK (labor_hours >= 0)
);

-- ---------- Материалы ----------
CREATE TABLE materials (
    material_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name        varchar(120) NOT NULL,
    unit        varchar(10)  NOT NULL,
    price       numeric(12, 2) NOT NULL CHECK (price >= 0),
    stock_qty   numeric(12, 3) NOT NULL DEFAULT 0 CHECK (stock_qty >= 0),
    min_stock   numeric(12, 3) NOT NULL DEFAULT 0 CHECK (min_stock >= 0)
);

COMMENT ON COLUMN materials.stock_qty IS 'Остаток, меняется триггером движений';

-- ---------- Спецификация изделия ----------
CREATE TABLE product_materials (
    product_id   integer NOT NULL REFERENCES products (product_id) ON DELETE CASCADE,
    material_id  integer NOT NULL REFERENCES materials (material_id),
    qty_per_unit numeric(12, 3) NOT NULL CHECK (qty_per_unit > 0),
    PRIMARY KEY (product_id, material_id)
);

-- ---------- Заказы ----------
CREATE TABLE orders (
    order_id     integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_number varchar(20) NOT NULL UNIQUE,
    client_id    integer     NOT NULL REFERENCES clients (client_id),
    master_id    integer     REFERENCES users (user_id),
    status       varchar(20) NOT NULL DEFAULT 'new'
        CHECK (status IN ('new', 'approved', 'in_production',
                          'ready', 'completed', 'cancelled')),
    created_at   timestamptz NOT NULL DEFAULT now(),
    due_date     date        NOT NULL
);

CREATE INDEX ix_orders_client ON orders (client_id);
CREATE INDEX ix_orders_status ON orders (status);

-- ---------- Позиции заказа ----------
CREATE TABLE order_items (
    order_item_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_id      integer NOT NULL REFERENCES orders (order_id) ON DELETE CASCADE,
    product_id    integer NOT NULL REFERENCES products (product_id),
    quantity      integer NOT NULL CHECK (quantity > 0),
    unit_price    numeric(12, 2) NOT NULL CHECK (unit_price >= 0)
);

CREATE INDEX ix_order_items_order ON order_items (order_id);

-- ---------- Платежи ----------
CREATE TABLE payments (
    payment_id integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_id   integer NOT NULL REFERENCES orders (order_id) ON DELETE CASCADE,
    paid_at    timestamptz NOT NULL DEFAULT now(),
    amount     numeric(12, 2) NOT NULL CHECK (amount > 0)
);

CREATE INDEX ix_payments_order ON payments (order_id);

-- ---------- Движения материалов ----------
CREATE TABLE material_movements (
    movement_id   bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    material_id   integer NOT NULL REFERENCES materials (material_id),
    movement_type varchar(10) NOT NULL CHECK (movement_type IN ('in', 'out')),
    quantity      numeric(12, 3) NOT NULL CHECK (quantity > 0),
    moved_at      timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_movements_material ON material_movements (material_id);

-- ---------- История статусов ----------
CREATE TABLE order_status_history (
    history_id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_id   integer NOT NULL REFERENCES orders (order_id) ON DELETE CASCADE,
    status     varchar(20) NOT NULL,
    changed_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX ix_history_order ON order_status_history (order_id);

-- ============================================================
--  ТРИГГЕРЫ
-- ============================================================

-- 1. Движение материала меняет остаток
CREATE OR REPLACE FUNCTION fn_apply_material_movement()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        UPDATE materials
           SET stock_qty = stock_qty + CASE NEW.movement_type
                                           WHEN 'in'  THEN  NEW.quantity
                                           ELSE            -NEW.quantity
                                       END
         WHERE material_id = NEW.material_id;

    ELSIF TG_OP = 'DELETE' THEN
        UPDATE materials
           SET stock_qty = stock_qty - CASE OLD.movement_type
                                           WHEN 'in'  THEN  OLD.quantity
                                           ELSE            -OLD.quantity
                                       END
         WHERE material_id = OLD.material_id;
    END IF;

    RETURN NULL;
END;
$$;

CREATE TRIGGER trg_material_movement_ai
AFTER INSERT ON material_movements
FOR EACH ROW EXECUTE FUNCTION fn_apply_material_movement();

CREATE TRIGGER trg_material_movement_ad
AFTER DELETE ON material_movements
FOR EACH ROW EXECUTE FUNCTION fn_apply_material_movement();

-- 2. Смена статуса заказа пишется в историю
CREATE OR REPLACE FUNCTION fn_log_order_status()
RETURNS trigger
LANGUAGE plpgsql
AS $$
BEGIN
    IF NEW.status IS DISTINCT FROM OLD.status THEN
        INSERT INTO order_status_history (order_id, status)
        VALUES (NEW.order_id, NEW.status);
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_order_status_update
AFTER UPDATE OF status ON orders
FOR EACH ROW EXECUTE FUNCTION fn_log_order_status();
