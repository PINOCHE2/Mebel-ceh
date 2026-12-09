-- ============================================================
--  Представления
--  Файл: 02_views.sql (безопасен для повторного запуска)
-- ============================================================

DROP VIEW IF EXISTS v_client_debt;
DROP VIEW IF EXISTS v_monthly_revenue;
DROP VIEW IF EXISTS v_master_workload;
DROP VIEW IF EXISTS v_material_requirements;
DROP VIEW IF EXISTS v_low_stock;
DROP VIEW IF EXISTS v_product_cost;
DROP VIEW IF EXISTS v_order_summary CASCADE;
DROP FUNCTION IF EXISTS fn_order_total(integer);

-- ---------- Сводка по заказу ----------
CREATE OR REPLACE VIEW v_order_summary AS
SELECT
    o.order_id,
    o.order_number,
    o.status,
    c.name        AS client_name,
    c.phone       AS client_phone,
    u.full_name   AS master_name,
    o.created_at,
    o.due_date,
    COALESCE(i.items_count, 0)::integer AS items_count,
    COALESCE(i.total_amount, 0)::numeric(14, 2) AS total_amount,
    COALESCE(p.paid_amount, 0)::numeric(14, 2)  AS paid_amount,
    ROUND(COALESCE(i.total_amount, 0) - COALESCE(p.paid_amount, 0), 2) AS debt
FROM orders o
JOIN clients c      ON c.client_id = o.client_id
LEFT JOIN users u   ON u.user_id = o.master_id
LEFT JOIN LATERAL (
    SELECT SUM(oi.quantity)              AS items_count,
           SUM(oi.quantity * oi.unit_price) AS total_amount
    FROM order_items oi
    WHERE oi.order_id = o.order_id
) i ON true
LEFT JOIN LATERAL (
    SELECT SUM(pay.amount) AS paid_amount
    FROM payments pay
    WHERE pay.order_id = o.order_id
) p ON true;

COMMENT ON VIEW v_order_summary IS 'Заказы с суммой, оплатой и долгом';

-- ---------- Материалы ниже минимума ----------
CREATE OR REPLACE VIEW v_low_stock AS
SELECT
    m.material_id,
    m.name,
    m.unit,
    m.stock_qty,
    m.min_stock,
    ROUND(m.min_stock - m.stock_qty, 3) AS shortage_qty
FROM materials m
WHERE m.stock_qty <= m.min_stock
ORDER BY m.stock_qty - m.min_stock;

COMMENT ON VIEW v_low_stock IS 'Материалы, требующие закупки';

-- ---------- Загрузка мастеров ----------
CREATE OR REPLACE VIEW v_master_workload AS
SELECT
    u.user_id AS master_id,
    u.full_name,
    COUNT(o.order_id) FILTER (
        WHERE o.status IN ('approved', 'in_production', 'ready')
    ) AS active_orders,
    COUNT(o.order_id) FILTER (
        WHERE o.status = 'completed'
    ) AS completed_orders
FROM users u
LEFT JOIN orders o ON o.master_id = u.user_id
WHERE u.role = 'master'
GROUP BY u.user_id, u.full_name
ORDER BY active_orders DESC, u.full_name;

COMMENT ON VIEW v_master_workload IS 'Активные и завершённые заказы по мастерам';

-- ---------- Выручка по месяцам ----------
CREATE OR REPLACE VIEW v_monthly_revenue AS
SELECT
    date_trunc('month', p.paid_at)::date AS month,
    SUM(p.amount)::numeric(14, 2)        AS revenue,
    COUNT(DISTINCT p.order_id)           AS paid_orders
FROM payments p
GROUP BY date_trunc('month', p.paid_at)
ORDER BY month;

COMMENT ON VIEW v_monthly_revenue IS 'Поступления денег по месяцам';
