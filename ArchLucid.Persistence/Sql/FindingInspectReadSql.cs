namespace ArchLucid.Persistence.Sql;

/// <summary>
///     SQL text for <see cref="Findings.DapperFindingInspectReadRepository" /> reads.
///     Kept as constants so unit tests can assert tenant/workspace/project predicates without a database.
/// </summary>
internal static class FindingInspectReadSql
{
    // A sealed inspect may only select a finding row from the manifest-pinned snapshot.
    private const string SealedSnapshotPredicate = """
        AND (r.GoldenManifestId IS NULL OR EXISTS (
            SELECT 1 FROM dbo.GoldenManifests m
            WHERE m.ManifestId = r.GoldenManifestId AND m.RunId = r.RunId
              AND m.TenantId = r.TenantId AND m.WorkspaceId = r.WorkspaceId AND m.ProjectId = r.ScopeProjectId
              AND m.FindingsSnapshotId = fs.FindingsSnapshotId
        ))
        """;

    /// <summary>Identity-only projection with the same scoped newest-run selection as inspect.</summary>
    public const string RunIdentity = """
        SELECT TOP 1 r.RunId
        FROM dbo.FindingRecords fr
        INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
        INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
        WHERE fr.FindingId = @FindingId
          AND fr.TenantId = @TenantId
          AND fr.WorkspaceId = @WorkspaceId
          AND fr.ProjectId = @ScopeProjectId
          AND r.TenantId = @TenantId
          AND r.WorkspaceId = @WorkspaceId
          AND r.ScopeProjectId = @ScopeProjectId
          AND r.ArchivedUtc IS NULL
        """ + "\n" + SealedSnapshotPredicate + "\n" + """
        ORDER BY r.CreatedUtc DESC, r.RunId DESC;
        """;

    // The child row is bound to the selected relational finding, not its reusable logical ID.
    internal const string TemporalHoldProjection = """
        (SELECT TOP (1)
             CASE WHEN DATALENGTH(fp.PropertyValue) <= 64
                  THEN CONVERT(nvarchar(32), fp.PropertyValue) ELSE N'' END
           FROM dbo.FindingProperties fp
          WHERE fp.FindingRecordId = fr.FindingRecordId
            AND fp.TenantId = fr.TenantId
            AND fp.WorkspaceId = fr.WorkspaceId
            AND fp.ProjectId = fr.ProjectId
            AND fp.PropertyKey COLLATE Latin1_General_100_BIN2 = @TemporalHoldKey
            AND DATALENGTH(fp.PropertyKey) = DATALENGTH(CONVERT(nvarchar(200), @TemporalHoldKey))
          ORDER BY fp.PropertySortOrder) AS TemporalConclusionHold,
        """;

    /// <summary>Primary inspect row including <c>PayloadJson</c>.</summary>
    public const string MainInspectWithTypedPayload = """
                                                     SELECT TOP 1
                                                         fr.FindingRecordId,
                                                         fr.FindingId,
                                                         fr.FindingType,
                                                         fr.Severity,
                                                         fr.PayloadJson,
                                                         fr.Title,
                                                         fr.Rationale,
                                                         fr.ModelDeploymentName,
                                                         JSON_VALUE(aet.TraceJson, '$.modelAlias') AS ModelAlias,
                                                         fr.PromptTemplateVersion,
                                                         fr.ConfidenceScore,
                                                         fr.EvaluationConfidenceScore,
                                                         fr.EvaluationConfidenceLevel,
                                                         fr.HumanReviewStatus,
                                                         fr.IsMuted,
                                                         fr.MuteReason,
                                                         fr.AssignedToUserId,
                                                         fr.RemediationDueUtc,
                                                         fr.ReasoningTrace,
                                                         fr.ReasoningTraceDigestSha256,
                                                         fr.Treatment,
                                                         fr.Classification,
                                                     """ + "\n" + TemporalHoldProjection + "\n" + """
                                                         ssb.SemanticSupportBand AS SemanticSupportBandOverlay,
                                                         r.RunId,
                                                         r.CurrentManifestVersion,
                                                         r.GoldenManifestId,
                                                         r.StructuralExecutionMode,
                                                         r.RealModeFellBackToSimulator,
                                                         dt.AppliedRuleIdsJson
                                                     FROM dbo.FindingRecords fr
                                                     INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
                                                     INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
                                                     LEFT JOIN dbo.AgentExecutionTraces aet ON aet.TraceId = fr.AgentExecutionTraceId
                                                                                            AND aet.RunId = r.RunId
                                                     LEFT JOIN dbo.DecisioningTraces dt
                                                         ON dt.DecisionTraceId = r.DecisionTraceId
                                                        AND dt.TenantId = r.TenantId
                                                        AND dt.WorkspaceId = r.WorkspaceId
                                                        AND dt.ProjectId = r.ScopeProjectId
                                                     LEFT JOIN dbo.FindingSemanticSupportBandOverlays ssb
                                                         ON ssb.FindingsSnapshotId = fr.FindingsSnapshotId
                                                        AND ssb.FindingId = fr.FindingId
                                                        AND ssb.TenantId = fr.TenantId
                                                        AND ssb.WorkspaceId = fr.WorkspaceId
                                                        AND ssb.ProjectId = fr.ProjectId
                                                     WHERE fr.FindingId = @FindingId
                                                       AND fr.TenantId = @TenantId
                                                       AND fr.WorkspaceId = @WorkspaceId
                                                       AND fr.ProjectId = @ScopeProjectId
                                                       AND r.TenantId = @TenantId
                                                       AND r.WorkspaceId = @WorkspaceId
                                                       AND r.ScopeProjectId = @ScopeProjectId
                                                       AND (@ExpectedRunId IS NULL OR r.RunId = @ExpectedRunId)
                                                       AND (r.ArchivedUtc IS NULL)
                                                     """ + "\n" + SealedSnapshotPredicate + "\n" + """
                                                     ORDER BY r.CreatedUtc DESC, r.RunId DESC;
                                                     """;

    /// <summary>Primary inspect row with payload omitted (metadata-only typed payload built in-process).</summary>
    public const string MainInspectWithoutTypedPayload = """
                                                        SELECT TOP 1
                                                            fr.FindingRecordId,
                                                            fr.FindingId,
                                                            fr.FindingType,
                                                            fr.Severity,
                                                            CAST(NULL AS nvarchar(max)) AS PayloadJson,
                                                            fr.Title,
                                                            fr.Rationale,
                                                            fr.ModelDeploymentName,
                                                            JSON_VALUE(aet.TraceJson, '$.modelAlias') AS ModelAlias,
                                                            fr.PromptTemplateVersion,
                                                            fr.ConfidenceScore,
                                                            fr.EvaluationConfidenceScore,
                                                            fr.EvaluationConfidenceLevel,
                                                            fr.HumanReviewStatus,
                                                            fr.IsMuted,
                                                            fr.MuteReason,
                                                            fr.AssignedToUserId,
                                                            fr.RemediationDueUtc,
                                                            fr.ReasoningTrace,
                                                            fr.ReasoningTraceDigestSha256,
                                                            fr.Treatment,
                                                            fr.Classification,
                                                        """ + "\n" + TemporalHoldProjection + "\n" + """
                                                            ssb.SemanticSupportBand AS SemanticSupportBandOverlay,
                                                            r.RunId,
                                                            r.CurrentManifestVersion,
                                                            r.GoldenManifestId,
                                                            r.StructuralExecutionMode,
                                                            r.RealModeFellBackToSimulator,
                                                            dt.AppliedRuleIdsJson
                                                        FROM dbo.FindingRecords fr
                                                        INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
                                                        INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
                                                        LEFT JOIN dbo.AgentExecutionTraces aet ON aet.TraceId = fr.AgentExecutionTraceId
                                                                                               AND aet.RunId = r.RunId
                                                        LEFT JOIN dbo.DecisioningTraces dt
                                                            ON dt.DecisionTraceId = r.DecisionTraceId
                                                           AND dt.TenantId = r.TenantId
                                                           AND dt.WorkspaceId = r.WorkspaceId
                                                           AND dt.ProjectId = r.ScopeProjectId
                                                        LEFT JOIN dbo.FindingSemanticSupportBandOverlays ssb
                                                            ON ssb.FindingsSnapshotId = fr.FindingsSnapshotId
                                                           AND ssb.FindingId = fr.FindingId
                                                           AND ssb.TenantId = fr.TenantId
                                                           AND ssb.WorkspaceId = fr.WorkspaceId
                                                           AND ssb.ProjectId = fr.ProjectId
                                                        WHERE fr.FindingId = @FindingId
                                                          AND fr.TenantId = @TenantId
                                                          AND fr.WorkspaceId = @WorkspaceId
                                                          AND fr.ProjectId = @ScopeProjectId
                                                          AND r.TenantId = @TenantId
                                                          AND r.WorkspaceId = @WorkspaceId
                                                          AND r.ScopeProjectId = @ScopeProjectId
                                                          AND (@ExpectedRunId IS NULL OR r.RunId = @ExpectedRunId)
                                                          AND (r.ArchivedUtc IS NULL)
                                                        """ + "\n" + SealedSnapshotPredicate + "\n" + """
                                                        ORDER BY r.CreatedUtc DESC, r.RunId DESC;
                                                        """;

    /// <summary>
    ///     Related nodes, rule text, recommended actions, audit row, latest disposition, and active waiver count.
    ///     FindingRecords and child rows filter tenant/workspace/project because FindingId is not unique within a tenant,
    ///     and run-only predicates can still surface a FindingRecords row when <c>fr.TenantId</c> diverges from the run.
    ///     Child rows loaded from <c>FindingRecords</c> also bind <c>r.RunId = @RunId</c> from the primary inspect row so
    ///     related nodes and actions cannot mix across snapshots of the same run or across reruns.
    /// </summary>
    public const string FollowUpBatch = """
                                       SELECT frn.NodeId
                                       FROM dbo.FindingRelatedNodes frn
                                       INNER JOIN dbo.FindingRecords fr ON fr.FindingRecordId = frn.FindingRecordId
                                       INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
                                       INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
                                       WHERE fr.FindingId = @FindingId
                                         AND fr.FindingRecordId = @FindingRecordId
                                         AND fr.TenantId = @TenantId
                                         AND fr.WorkspaceId = @WorkspaceId
                                         AND fr.ProjectId = @ScopeProjectId
                                         AND frn.TenantId = @TenantId
                                         AND frn.WorkspaceId = @WorkspaceId
                                         AND frn.ProjectId = @ScopeProjectId
                                         AND r.TenantId = @TenantId
                                         AND r.WorkspaceId = @WorkspaceId
                                         AND r.ScopeProjectId = @ScopeProjectId
                                         AND r.RunId = @RunId
                                       ORDER BY frn.SortOrder;

                                       SELECT tra.RuleText
                                       FROM dbo.FindingTraceRulesApplied tra
                                       INNER JOIN dbo.FindingRecords fr ON fr.FindingRecordId = tra.FindingRecordId
                                       INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
                                       INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
                                       WHERE fr.FindingId = @FindingId
                                         AND fr.FindingRecordId = @FindingRecordId
                                         AND fr.TenantId = @TenantId
                                         AND fr.WorkspaceId = @WorkspaceId
                                         AND fr.ProjectId = @ScopeProjectId
                                         AND tra.TenantId = @TenantId
                                         AND tra.WorkspaceId = @WorkspaceId
                                         AND tra.ProjectId = @ScopeProjectId
                                         AND r.TenantId = @TenantId
                                         AND r.WorkspaceId = @WorkspaceId
                                         AND r.ScopeProjectId = @ScopeProjectId
                                         AND r.RunId = @RunId
                                       ORDER BY tra.SortOrder;

                                       SELECT fra.ActionText
                                       FROM dbo.FindingRecommendedActions fra
                                       INNER JOIN dbo.FindingRecords fr ON fr.FindingRecordId = fra.FindingRecordId
                                       INNER JOIN dbo.FindingsSnapshots fs ON fs.FindingsSnapshotId = fr.FindingsSnapshotId
                                       INNER JOIN dbo.Runs r ON r.RunId = fs.RunId
                                       WHERE fr.FindingId = @FindingId
                                         AND fr.FindingRecordId = @FindingRecordId
                                         AND fr.TenantId = @TenantId
                                         AND fr.WorkspaceId = @WorkspaceId
                                         AND fr.ProjectId = @ScopeProjectId
                                         AND fra.TenantId = @TenantId
                                         AND fra.WorkspaceId = @WorkspaceId
                                         AND fra.ProjectId = @ScopeProjectId
                                         AND r.TenantId = @TenantId
                                         AND r.WorkspaceId = @WorkspaceId
                                         AND r.ScopeProjectId = @ScopeProjectId
                                         AND r.RunId = @RunId
                                       ORDER BY fra.SortOrder;

                                       SELECT TOP 1 ae.EventId
                                       FROM dbo.AuditEvents ae
                                       WHERE ae.RunId = @RunId
                                         AND ae.TenantId = @TenantId
                                         AND ae.WorkspaceId = @WorkspaceId
                                         AND ae.ProjectId = @ScopeProjectId
                                         AND ae.EventType = @EventType
                                       ORDER BY ae.OccurredUtc DESC, ae.EventId DESC;

                                       SELECT TOP 1 e.Disposition, e.OccurredAtUtc, e.RevisitDueUtc, e.EventId, e.ReviewerUserId, c.RowVersionStamp
                                       FROM dbo.FindingCurrentDispositions AS c
                                       INNER JOIN dbo.FindingReviewEvents AS e
                                           ON c.TenantId = e.TenantId
                                          AND c.WorkspaceId = e.WorkspaceId
                                          AND c.ProjectId = e.ProjectId
                                          AND c.FindingId = e.FindingId
                                          AND c.CurrentEventId = e.EventId
                                       WHERE c.TenantId = @TenantId
                                         AND c.WorkspaceId = @WorkspaceId
                                         AND c.ProjectId = @ScopeProjectId
                                         AND c.FindingId = @FindingId
                                         AND (@RequireExactRun = 0 OR e.RunId = @RunId)
                                         AND e.Disposition IS NOT NULL;

                                       SELECT COUNT_BIG(1)
                                       FROM dbo.RiskExceptions
                                       WHERE TenantId = @TenantId
                                         AND WorkspaceId = @WorkspaceId
                                         AND ProjectId = @ScopeProjectId
                                         AND FindingId = @FindingId
                                         AND (@RequireExactRun = 0 OR RunId = @RunId)
                                         AND Status = @ActiveStatus
                                         AND ExpiresAtUtc > SYSUTCDATETIME();
                                       """;
}
