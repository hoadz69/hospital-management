import type { TemplateLibraryClient, TemplateLibraryResult } from "../services/templateLibraryClient";
import { createTemplateLibraryClient } from "../services/templateLibraryClient";
import { createClinicTemplateRegistryClient, type TemplateSummary } from "@clinic-saas/api-client";

async function assertTemplateRegistryClient() {
  const registryClient = createClinicTemplateRegistryClient({
    baseUrl: "http://127.0.0.1:5005",
    tenantId: "11111111-1111-1111-1111-111111111111",
    clinicRole: "clinic.admin"
  });

  const templates: TemplateSummary[] = await registryClient.listTemplates();

  templates[0]?.templateKey satisfies string | undefined;
  templates[0]?.supportedModes[0] satisfies string | undefined;
}

async function assertClinicTemplateLibraryClient() {
  const client: TemplateLibraryClient = createTemplateLibraryClient({
    baseUrl: "http://127.0.0.1:5005",
    tenantId: "11111111-1111-1111-1111-111111111111",
    clinicRole: "clinic.admin",
    mode: "mock",
    fallbackToMock: true
  });

  const result: TemplateLibraryResult = await client.listTemplates();

  result.items[0]?.name satisfies string | undefined;
  result.source satisfies "api" | "mock";
}

void assertTemplateRegistryClient;
void assertClinicTemplateLibraryClient;
