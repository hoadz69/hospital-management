import { createRouter, createWebHistory } from "vue-router";
import HomePage from "../pages/HomePage.vue";
import ServicesPage from "../pages/ServicesPage.vue";
import ServiceDetailPage from "../pages/ServiceDetailPage.vue";
import BookingPage from "../pages/BookingPage.vue";
import DoctorsPage from "../pages/DoctorsPage.vue";

export const homeRoutePath = "/";
export const servicesRoutePath = "/services";
export const serviceDetailRoutePath = "/services/:slug";
export const doctorsRoutePath = "/doctors";
export const bookingRoutePath = "/booking";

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
      path: homeRoutePath,
      component: HomePage
    },
    {
      path: servicesRoutePath,
      component: ServicesPage
    },
    {
      path: serviceDetailRoutePath,
      component: ServiceDetailPage
    },
    {
      path: doctorsRoutePath,
      component: DoctorsPage
    },
    {
      path: bookingRoutePath,
      component: BookingPage
    },
    {
      path: "/:pathMatch(.*)*",
      redirect: "/"
    }
  ]
});
