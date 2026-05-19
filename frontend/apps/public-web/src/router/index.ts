import { createRouter, createWebHistory } from "vue-router";
import HomePage from "../pages/HomePage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import BookingPage from "../pages/BookingPage.vue";

export const router = createRouter({
  history: createWebHistory(),
  scrollBehavior(to, _from, savedPosition) {
    if (to.hash) {
      return { el: to.hash, behavior: "smooth" };
    }

    return savedPosition ?? { top: 0 };
  },
  routes: [
    {
      path: "/",
      component: HomePage
    },
    {
      path: "/services",
      component: ServicesPage
    },
    {
      path: "/booking",
      component: BookingPage
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/"
    }
  ]
});
