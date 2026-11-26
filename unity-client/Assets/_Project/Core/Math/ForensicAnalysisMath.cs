using System.Collections.Generic;
using UnityEngine;
using TheLastEvidence.Core.Config;
using TheLastEvidence.Core.Contracts;

namespace TheLastEvidence.Core.Math
{
    /// <summary>
    /// Deterministic weighted forensic analysis calculator.
    /// Never uses random values; preserves uncertainty via normalized shares and confidence metrics.
    /// </summary>
    public static class ForensicAnalysisMath
    {
        public static ForensicAnalysisReport ComputeSuspectRanking(
            string matchId,
            IReadOnlyList<LobbyPlayerInfo> players,
            IReadOnlyList<ServerEvidenceRecord> submittedRecords,
            IReadOnlyList<InnocentAlibiRecord> verifiedAlibis,
            ForensicWeightsConfigSO config)
        {
            var report = new ForensicAnalysisReport { MatchId = matchId };
            if (players == null || players.Count == 0)
            {
                return report;
            }

            float minBaseline = config != null ? config.minimumBaselineSuspicion : 1f;
            float contaminatedMult = config != null ? config.contaminatedConfidenceMultiplier : 0.5f;
            float tamperingBonus = config != null ? config.confirmedTamperingBonus : 20f;
            float alibiReduction = config != null ? config.verifiedInnocentAlibiReduction : 18f;

            var entriesByUser = new Dictionary<string, SuspectRankingEntry>(players.Count);
            for (int i = 0; i < players.Count; i++)
            {
                entriesByUser[players[i].UserId] = new SuspectRankingEntry
                {
                    UserId = players[i].UserId,
                    DisplayName = players[i].DisplayName,
                    RawSuspicionScore = minBaseline,
                    ConfidenceScore = 0f
                };
            }

            int compromisedCount = 0;
            float totalConfidenceAcc = 0f;

            if (submittedRecords != null)
            {
                report.SubmittedClueCount = submittedRecords.Count;
                for (int i = 0; i < submittedRecords.Count; i++)
                {
                    ServerEvidenceRecord ev = submittedRecords[i];
                    if (ev == null || string.IsNullOrEmpty(ev.LinkedSuspectUserId) || !entriesByUser.TryGetValue(ev.LinkedSuspectUserId, out SuspectRankingEntry entry))
                    {
                        continue;
                    }

                    float baseWeight = config != null ? config.GetWeight(ev.Category) : 15f;
                    float integrityFactor = ev.IntegrityStatus == EvidenceIntegrityStatus.Contaminated
                        ? contaminatedMult
                        : 1.0f;

                    if (ev.IntegrityStatus != EvidenceIntegrityStatus.Intact)
                    {
                        compromisedCount++;
                    }

                    float reliability = Mathf.Clamp01(ev.ReliabilityValue);
                    float contribution = baseWeight * reliability * integrityFactor;

                    if (ev.TamperingDetectedByDetectives)
                    {
                        contribution += tamperingBonus * 0.5f;
                        entry.SupportingClueSummaries.Add($"Tampering detected near {ev.LocationZone} ({ev.Category})");
                    }
                    else
                    {
                        entry.SupportingClueSummaries.Add($"{ev.Category} @ {ev.LocationZone} ({Mathf.RoundToInt(reliability * 100f)}% rel)");
                    }

                    entry.RawSuspicionScore += contribution;
                    entry.ConfidenceScore = Mathf.Clamp01(entry.ConfidenceScore + (0.2f * reliability * integrityFactor));
                    totalConfidenceAcc += reliability * integrityFactor;
                }
            }

            if (verifiedAlibis != null)
            {
                for (int i = 0; i < verifiedAlibis.Count; i++)
                {
                    InnocentAlibiRecord alibi = verifiedAlibis[i];
                    if (alibi != null && entriesByUser.TryGetValue(alibi.UserId, out SuspectRankingEntry entry))
                    {
                        entry.RawSuspicionScore = Mathf.Max(minBaseline, entry.RawSuspicionScore - alibiReduction);
                        entry.SupportingClueSummaries.Add($"Verified alibi in {alibi.ZoneId}");
                    }
                }
            }

            report.CompromisedClueCount = compromisedCount;
            report.OverallConfidence = report.SubmittedClueCount > 0
                ? Mathf.Clamp01(totalConfidenceAcc / report.SubmittedClueCount)
                : 0f;

            float totalRaw = 0f;
            foreach (SuspectRankingEntry entry in entriesByUser.Values)
            {
                totalRaw += Mathf.Max(0f, entry.RawSuspicionScore);
                report.RankedSuspects.Add(entry);
            }

            for (int i = 0; i < report.RankedSuspects.Count; i++)
            {
                SuspectRankingEntry entry = report.RankedSuspects[i];
                entry.NormalizedSuspicionPercent = totalRaw > 0.001f
                    ? (entry.RawSuspicionScore / totalRaw) * 100f
                    : 100f / Mathf.Max(1, report.RankedSuspects.Count);
            }

            report.RankedSuspects.Sort((a, b) =>
            {
                int cmp = b.RawSuspicionScore.CompareTo(a.RawSuspicionScore);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.UserId, b.UserId);
            });

            return report;
        }
    }
}
