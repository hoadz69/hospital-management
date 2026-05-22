import {
  buildNotificationFilterCounts,
  filterNotificationItems,
  markNotificationItemsRead,
  type NotificationInboxItem
} from "../components/notificationsInboxModel";

const items: NotificationInboxItem[] = [
  {
    id: "booking-1",
    title: "Booking confirmed",
    message: "Da xac nhan lich hen.",
    timeAgo: "2 phut truoc",
    type: "booking",
    unread: true,
    icon: "ok",
    tone: "success"
  },
  {
    id: "payment-1",
    title: "Payment received",
    message: "Da nhan thanh toan.",
    timeAgo: "10 phut truoc",
    type: "payment",
    unread: true,
    icon: "card",
    tone: "payment"
  },
  {
    id: "alert-1",
    title: "Domain verified",
    message: "Domain da verify.",
    timeAgo: "1 gio truoc",
    type: "alert",
    unread: false,
    icon: "www",
    tone: "info"
  }
];

const countsBefore = buildNotificationFilterCounts(items);
const readItems = markNotificationItemsRead(items);
const countsAfter = buildNotificationFilterCounts(readItems);
const unreadAfter = filterNotificationItems(readItems, "unread");

countsBefore.unread satisfies number;
countsAfter.unread satisfies number;
readItems satisfies NotificationInboxItem[];
unreadAfter satisfies NotificationInboxItem[];

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(countsBefore.unread === 2, "Unread count must be derived from current inbox items.");
assert(items.some((item) => item.unread), "Fixture should start with unread items.");
assert(readItems.every((item) => !item.unread), "Mark all read should clear unread state on every item.");
assert(items.some((item) => item.unread), "Mark all read should not mutate the original items array.");
assert(countsAfter.unread === 0, "Unread count should be zero after marking all items read.");
assert(unreadAfter.length === 0, "Unread filter should be empty after marking all items read.");
