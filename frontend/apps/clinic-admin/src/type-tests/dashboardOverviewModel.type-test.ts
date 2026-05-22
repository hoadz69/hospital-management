import {
  dashboardQuickActions,
  getDashboardQuickActionRoute
} from "../components/dashboardOverviewModel";

dashboardQuickActions[0]?.to satisfies string | undefined;

getDashboardQuickActionRoute(dashboardQuickActions[0]) satisfies string;
