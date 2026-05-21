export type PatientMessageSender = "patient" | "doctor";

export const patientMessageConversations = [
  {
    id: "thread-lan",
    doctorName: "BS. Nguyen Thanh Lan",
    specialty: "Noi tong quat",
    lastMessage: "Neu dau bung tang hoac sot, vui long dat lich tai kham som.",
    timestamp: "08:20",
    unreadCount: 2,
    messages: [
      {
        id: "lan-1",
        sender: "doctor",
        body: "Chi da xem ket qua xet nghiem moi. Duong huyet can theo doi them.",
        timestamp: "08:12",
        attachment: undefined
      },
      {
        id: "lan-2",
        sender: "patient",
        body: "Em can dieu chinh thuc don hay dung them thuoc khong bac si?",
        timestamp: "08:16",
        attachment: undefined
      },
      {
        id: "lan-3",
        sender: "doctor",
        body: "Tam thoi giu don hien tai, han che do ngot va dat lich tai kham trong 2 tuan.",
        timestamp: "08:20",
        attachment: "Huong dan an uong.pdf"
      }
    ]
  },
  {
    id: "thread-ha",
    doctorName: "BS. Le Ha",
    specialty: "Xet nghiem",
    lastMessage: "Ket qua mo mau se co trong chieu nay.",
    timestamp: "Hom qua",
    unreadCount: 0,
    messages: [
      {
        id: "ha-1",
        sender: "patient",
        body: "Bac si cho em hoi ket qua mo mau da co chua?",
        timestamp: "14:05",
        attachment: undefined
      },
      {
        id: "ha-2",
        sender: "doctor",
        body: "Phong xet nghiem dang xu ly. Ket qua du kien cap nhat trong chieu nay.",
        timestamp: "14:18",
        attachment: undefined
      }
    ]
  },
  {
    id: "thread-minh",
    doctorName: "BS. Tran Minh",
    specialty: "Chan doan hinh anh",
    lastMessage: "Da gui lai phieu sieu am de chi luu trong ho so.",
    timestamp: "18/05",
    unreadCount: 1,
    messages: [
      {
        id: "minh-1",
        sender: "doctor",
        body: "Da gui lai phieu sieu am de chi luu trong ho so.",
        timestamp: "18/05",
        attachment: "Phieu sieu am bung.pdf"
      }
    ]
  }
] as const;

export const patientMessageSafetyNote = "Tin nhan duoc ma hoa dau cuoi. Khong dung cho cap cuu.";

export const patientMessageUnavailableStatus =
  "Dang cho notification-service, realtime messaging va bao mat dau cuoi. Chua gui tin, dinh kem tep, luu da doc hay mo ket noi thoi gian thuc.";
