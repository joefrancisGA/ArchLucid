/* Compare timestamps so crossing a clock-hour boundary cannot trigger an early SLA status. */
IF OBJECT_ID(N'dbo.MarketingPricingQuoteRequests', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.MarketingPricingQuoteRequests', N'FirstResponseUtc') IS NOT NULL
BEGIN
    EXEC(N'
CREATE OR ALTER VIEW dbo.MarketingPricingQuoteRequestsAging AS
SELECT
    r.Id,
    r.WorkEmail,
    r.CompanyName,
    r.TierInterest,
    r.CreatedUtc,
    r.Status,
    r.FirstResponseUtc,
    r.AssignedOwner,
    CAST(DATEDIFF(SECOND, r.CreatedUtc, SYSUTCDATETIME()) AS DECIMAL(18, 4)) / 3600.0 AS AgeHours,
    CASE
        WHEN r.CreatedUtc <= DATEADD(HOUR, -24, SYSUTCDATETIME()) THEN N''breach at 24h''
        WHEN r.CreatedUtc <= DATEADD(HOUR, -18, SYSUTCDATETIME()) THEN N''warn at 18h''
        ELSE N''ok''
    END AS BreachStatus
FROM dbo.MarketingPricingQuoteRequests AS r
WHERE r.Status = N''Open''
  AND r.FirstResponseUtc IS NULL;
');
END;
GO
