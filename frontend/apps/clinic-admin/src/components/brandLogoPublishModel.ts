import type { ClinicWebsiteSettingsClient } from "../services/websiteSettingsClient";

export type BrandPublishConfirmation = {
  response: Awaited<ReturnType<ClinicWebsiteSettingsClient["publishWebsite"]>>;
  statusMessage: string;
};

function formatBrandPublishTimestamp(value: string) {
  const timestamp = new Date(value).getTime();
  if (Number.isNaN(timestamp)) {
    return "vừa publish";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit"
  }).format(timestamp);
}

export async function confirmBrandPublish(
  client: ClinicWebsiteSettingsClient
): Promise<BrandPublishConfirmation> {
  const response = await client.publishWebsite();

  return {
    response,
    statusMessage: `Đã publish ${response.version} lên Website CMS lúc ${formatBrandPublishTimestamp(
      response.publishedAt
    )} (${response.status}).`
  };
}
