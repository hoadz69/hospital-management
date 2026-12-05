import {
  buildBuilderPublishHistoryCsv,
  buildBuilderPublishHistoryExportFileName,
  type BuilderPublishHistoryRow
} from "../components/websiteBuilderContentModel";

const rows: BuilderPublishHistoryRow[] = [
  {
    id: "live",
    versionLabel: "LIVE",
    publishedAt: "22/05/2026 10:30",
    actor: "Mai, Admin",
    summary: 'Updated "hero" copy',
    isLive: true,
    canRestore: false
  }
];

const csv = buildBuilderPublishHistoryCsv(rows);

csv satisfies string;
buildBuilderPublishHistoryExportFileName("api") satisfies string;
buildBuilderPublishHistoryExportFileName("mock") satisfies string;
