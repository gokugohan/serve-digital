-- Sets a provisional AEAE risk level (DL 34/2017) on every CAE-TL class, by section.
-- The risk tier is licensing guidance from the Ministry of Commerce, not part of DL 83/2022,
-- so the catalog ships Unclassified; this fills in sensible defaults so authorizations can issue.
-- Safe to re-run. Replace with the Ministry's real classification when available.

UPDATE registry."EconomicActivities"
SET "RiskLevel" = CASE "SectionCode"
    -- High: health/safety/environment hazards
    WHEN 'B' THEN 'High'  -- Extractive industries
    WHEN 'D' THEN 'High'  -- Electricity, gas, steam
    WHEN 'E' THEN 'High'  -- Water, sanitation, waste
    WHEN 'F' THEN 'High'  -- Construction
    WHEN 'Q' THEN 'High'  -- Human health & social work
    -- Medium: moderate oversight (food, transport, agriculture, manufacturing)
    WHEN 'A' THEN 'Medium'  -- Agriculture, animal, fishing
    WHEN 'C' THEN 'Medium'  -- Manufacturing
    WHEN 'H' THEN 'Medium'  -- Transport & storage
    WHEN 'I' THEN 'Medium'  -- Accommodation & food service
    WHEN 'K' THEN 'Medium'  -- Finance & insurance
    WHEN 'P' THEN 'Medium'  -- Education
    -- Low: services, trade, offices
    ELSE 'Low'
  END,
  "UpdatedAtUtc" = now()
WHERE "RiskLevel" = 'Unclassified';  -- only classes not yet classified
