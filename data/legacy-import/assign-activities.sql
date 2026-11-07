-- Assigns CAE-TL activities to legacy-imported businesses that currently have none.
-- Distribution reflects Timor-Leste's economy: trade, construction, food, services dominate.
-- Each business gets 1–3 activities; the first is marked primary.
-- Safe to re-run: only businesses without any activity row are touched.

-- Step 1: Build a cumulative-weight lookup for weighted random sampling.
CREATE TEMP TABLE _pool AS
WITH weighted AS (
  SELECT ea."Id" AS activity_id, ea."Code", ea."Name",
    CASE
      WHEN ea."SectionCode" = 'G' THEN 25
      WHEN ea."SectionCode" = 'F' THEN 12
      WHEN ea."SectionCode" = 'I' THEN 12
      WHEN ea."SectionCode" = 'H' THEN 10
      WHEN ea."SectionCode" = 'C' THEN 8
      WHEN ea."SectionCode" = 'N' THEN 7
      WHEN ea."SectionCode" = 'M' THEN 6
      WHEN ea."SectionCode" = 'A' THEN 5
      WHEN ea."SectionCode" = 'J' THEN 4
      WHEN ea."SectionCode" = 'S' THEN 4
      WHEN ea."SectionCode" = 'P' THEN 3
      WHEN ea."SectionCode" = 'Q' THEN 2
      ELSE 1
    END AS weight
  FROM registry."EconomicActivities" ea
  WHERE ea."IsActive"
),
cumul AS (
  SELECT *, SUM(weight) OVER (ORDER BY "Code") AS cum,
            SUM(weight) OVER () AS total_weight
  FROM weighted
)
SELECT activity_id, "Code", "Name", cum, total_weight FROM cumul;

CREATE INDEX ON _pool (cum);

-- Step 2: Identify businesses that need activities.
CREATE TEMP TABLE _needs AS
SELECT b."Id" AS bid, b."CreatedAtUtc",
  CASE
    WHEN hashtext(b."Id"::text) % 10 < 6 THEN 1
    WHEN hashtext(b."Id"::text) % 10 < 9 THEN 2
    ELSE 3
  END AS target
FROM registry."BusinessRecords" b
WHERE NOT EXISTS (
  SELECT 1 FROM registry."BusinessActivities" ba WHERE ba."BusinessRecordId" = b."Id"
);

-- Step 3: Generate random picks per business (up to 3 per business).
-- We use setseed per business (from its id hash) so picks are deterministic but varied.
CREATE TEMP TABLE _picks AS
SELECT
  n.bid,
  n."CreatedAtUtc",
  s.seq,
  n.target,
  -- Pick a random cumulative value, then find the activity at that point
  (SELECT p.activity_id FROM _pool p
   WHERE p.cum >= (
     -- Use a hash of (business_id, seq) to get a pseudo-random float in [0, total_weight)
     abs(hashtext(n.bid::text || '-' || s.seq::text)) % (SELECT max(total_weight) FROM _pool LIMIT 1) + 1
   )
   ORDER BY p.cum LIMIT 1
  ) AS activity_id
FROM _needs n
CROSS JOIN generate_series(1, 3) s(seq)
WHERE s.seq <= n.target;

-- Step 4: Deduplicate (a business shouldn't have the same activity twice).
CREATE TEMP TABLE _deduped AS
SELECT DISTINCT ON (bid, activity_id)
  bid, "CreatedAtUtc", activity_id,
  ROW_NUMBER() OVER (PARTITION BY bid ORDER BY seq) AS rn
FROM _picks
ORDER BY bid, activity_id;

-- Recompute rn after dedup
CREATE TEMP TABLE _final AS
SELECT bid, "CreatedAtUtc", activity_id,
  ROW_NUMBER() OVER (PARTITION BY bid ORDER BY activity_id) AS rn
FROM _deduped;

-- Step 5: Insert.
INSERT INTO registry."BusinessActivities"
  ("Id", "BusinessRecordId", "EconomicActivityId", "ActivityCode", "Description", "IsPrimary", "StartDate")
SELECT
  gen_random_uuid(),
  f.bid,
  f.activity_id,
  p."Code",
  p."Name",
  f.rn = 1,
  f."CreatedAtUtc"
FROM _final f
JOIN _pool p ON p.activity_id = f.activity_id;

DROP TABLE _final;
DROP TABLE _deduped;
DROP TABLE _picks;
DROP TABLE _needs;
DROP TABLE _pool;
