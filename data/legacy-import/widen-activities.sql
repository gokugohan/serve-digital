-- Widens the activity spread so the register has a realistic long tail: most businesses keep
-- 1–2 activities, a middle band has 3–4, a few hundred diversified groups have 5–7, and a small
-- set reaches ~12 (like real trading groups spanning retail, wholesale, transport and services).
-- Only ADDS secondary activities; the existing primary of each business is never changed.
-- Deterministic (seeded by business id) and safe to re-run: a business already at/above its
-- target gets nothing new, and an activity it already holds is never added twice.

-- Step 1: cumulative-weight pool (same sector weights as the first assignment).
CREATE TEMP TABLE _pool AS
WITH weighted AS (
  SELECT ea."Id" AS activity_id, ea."Code", ea."Name",
    CASE ea."SectionCode"
      WHEN 'G' THEN 25 WHEN 'F' THEN 12 WHEN 'I' THEN 12 WHEN 'H' THEN 10
      WHEN 'C' THEN 8  WHEN 'N' THEN 7  WHEN 'M' THEN 6  WHEN 'A' THEN 5
      WHEN 'J' THEN 4  WHEN 'S' THEN 4  WHEN 'P' THEN 3  WHEN 'Q' THEN 2
      ELSE 1
    END AS weight
  FROM registry."EconomicActivities" ea
  WHERE ea."IsActive"
),
cumul AS (
  SELECT *, SUM(weight) OVER (ORDER BY "Code") AS cum, SUM(weight) OVER () AS total_weight
  FROM weighted
)
SELECT activity_id, "Code", "Name", cum, total_weight FROM cumul;
CREATE INDEX ON _pool (cum);

-- Step 2: target total-activity count per business, from a hash bucket (0–99).
--   50% -> 1,  25% -> 2,  13% -> 3–4,  9% -> 5–7,  3% -> 8–12
CREATE TEMP TABLE _target AS
SELECT b."Id" AS bid, b."CreatedAtUtc",
  (SELECT count(*) FROM registry."BusinessActivities" ba WHERE ba."BusinessRecordId" = b."Id") AS current_count,
  CASE
    WHEN abs(hashtext(b."Id"::text)) % 100 < 50 THEN 1
    WHEN abs(hashtext(b."Id"::text)) % 100 < 75 THEN 2
    WHEN abs(hashtext(b."Id"::text)) % 100 < 88 THEN 3 + (abs(hashtext(b."Id"::text || 'n')) % 2)          -- 3–4
    WHEN abs(hashtext(b."Id"::text)) % 100 < 97 THEN 5 + (abs(hashtext(b."Id"::text || 'n')) % 3)          -- 5–7
    ELSE 8 + (abs(hashtext(b."Id"::text || 'n')) % 5)                                                       -- 8–12
  END AS target
FROM registry."BusinessRecords" b;

-- Step 3: for businesses below target, generate candidate secondaries (weighted random),
-- drop any the business already holds, keep distinct ones up to the shortfall.
CREATE TEMP TABLE _add AS
WITH shortfall AS (
  SELECT bid, "CreatedAtUtc", target - current_count AS need
  FROM _target WHERE target > current_count
),
candidates AS (
  SELECT s.bid, s."CreatedAtUtc", s.need, g.seq,
    (SELECT p.activity_id FROM _pool p
     WHERE p.cum >= (abs(hashtext(s.bid::text || '-' || g.seq::text)) % (SELECT max(total_weight) FROM _pool) + 1)
     ORDER BY p.cum LIMIT 1) AS activity_id
  FROM shortfall s
  CROSS JOIN generate_series(1, 30) g(seq)   -- over-generate; dedup + shortfall trim below
),
fresh AS (  -- drop activities the business already holds
  SELECT c.* FROM candidates c
  WHERE NOT EXISTS (
    SELECT 1 FROM registry."BusinessActivities" ba
    WHERE ba."BusinessRecordId" = c.bid AND ba."EconomicActivityId" = c.activity_id)
),
distinct_picks AS (
  SELECT DISTINCT ON (bid, activity_id) bid, "CreatedAtUtc", need, activity_id, seq
  FROM fresh ORDER BY bid, activity_id, seq
),
ranked AS (
  SELECT *, ROW_NUMBER() OVER (PARTITION BY bid ORDER BY seq) AS rn
  FROM distinct_picks
)
SELECT bid, "CreatedAtUtc", activity_id FROM ranked WHERE rn <= need;

-- Step 4: insert the new secondaries (never primary — every business already has its primary).
INSERT INTO registry."BusinessActivities"
  ("Id", "BusinessRecordId", "EconomicActivityId", "ActivityCode", "Description", "IsPrimary", "StartDate")
SELECT gen_random_uuid(), a.bid, a.activity_id, p."Code", p."Name", false, a."CreatedAtUtc"
FROM _add a JOIN _pool p ON p.activity_id = a.activity_id;

DROP TABLE _add;
DROP TABLE _target;
DROP TABLE _pool;
