import type { DomainDnsSslState } from "@clinic-saas/shared-types";
import TenantDetailDrawer from "../components/TenantDetailDrawer.vue";

type DrawerProps = InstanceType<typeof TenantDetailDrawer>["$props"];
type DrawerEmit = InstanceType<typeof TenantDetailDrawer>["$emit"];

declare const domainStates: DomainDnsSslState[];
declare const emit: DrawerEmit;

const props: DrawerProps = {
  open: true,
  domainStates,
  domainOperationsLoading: false,
  domainOperationsError: null,
  retryingDomainId: null
};

emit("retryDomainDns", "domain-id");

void props;

