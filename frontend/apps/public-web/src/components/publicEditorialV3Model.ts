import type { ClinicService, StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";

export type BlogCategory =
  | "Tất cả"
  | "Tim mạch"
  | "Nội tiết"
  | "Dinh dưỡng"
  | "Mẹ & Bé"
  | "Tâm lý"
  | "Tầm soát định kỳ";

export type BlogArticleMetric = {
  value: string;
  label: string;
};

export type BlogArticleSection = {
  id: string;
  heading: string;
  paragraphs: string[];
};

export type BlogArticle = {
  slug: string;
  category: Exclude<BlogCategory, "Tất cả">;
  title: string;
  excerpt: string;
  publishedAt: string;
  readTime: string;
  doctorName: string;
  doctorTitle: string;
  doctorInitials: string;
  coverMetrics: BlogArticleMetric[];
  keyTakeaways: string[];
  clinicalQuote: {
    text: string;
    attribution: string;
  };
  sections: BlogArticleSection[];
  featured?: boolean;
};

export const blogCategories: readonly BlogCategory[] = [
  "Tất cả",
  "Tim mạch",
  "Nội tiết",
  "Dinh dưỡng",
  "Mẹ & Bé",
  "Tâm lý",
  "Tầm soát định kỳ"
];

export const defaultBlogArticles: readonly BlogArticle[] = [
  {
    slug: "tam-soat-tim-mach-som-sau-tuoi-35",
    category: "Tim mạch",
    title: "Tầm soát tim mạch sớm sau tuổi 35: Hướng dẫn xét nghiệm và chỉ số huyết áp mục tiêu",
    excerpt:
      "Phát hiện sớm rối loạn lipid máu, tăng huyết áp ẩn giấu và nguy cơ mạch vành bằng phác đồ tầm soát chuẩn AHA/ESC chỉ trong 60 phút.",
    publishedAt: "18/05/2026",
    readTime: "7 phút đọc",
    doctorName: "BS. CKII Trần Quốc Huy",
    doctorTitle: "Trưởng khoa Tim mạch · 16 năm kinh nghiệm",
    doctorInitials: "QH",
    featured: true,
    coverMetrics: [
      { value: "< 120/80", label: "Huyết áp mục tiêu (mmHg)" },
      { value: "< 2.6", label: "LDL-C khuyến nghị (mmol/L)" },
      { value: "6 tháng", label: "Chu kỳ theo dõi định kỳ" }
    ],
    keyTakeaways: [
      "Hơn 42% ca tăng huyết áp giai đoạn 1 không có triệu chứng cơ năng rõ rệt trong 3 năm đầu.",
      "Bộ 4 xét nghiệm nền tảng gồm: Lipid máu đầy đủ, HbA1c, điện tâm đồ 12 chuyển đạo và siêu âm Doppler tim.",
      "Thay đổi lối sống DASH kết hợp 150 phút vận động nhịp tim vùng 2/tuần giúp giảm 24% biến cố tim mạch."
    ],
    clinicalQuote: {
      text: "Tầm soát tim mạch không đợi đến khi đau ngực. Một bản đo điện tâm đồ và bilan lipid định kỳ ở tuổi 35 có thể thay đổi toàn bộ tiên lượng 20 năm sau.",
      attribution: "BS. CKII Trần Quốc Huy — Khoa Tim mạch"
    },
    sections: [
      {
        id: "vi-sao-can-tam-soat",
        heading: "1. Vì sao tuổi 35 là cột mốc vàng để tầm soát?",
        paragraphs: [
          "Từ sau tuổi 35, độ đàn hồi thành mạch bắt đầu suy giảm tự nhiên khoảng 1–1.5% mỗi năm, đồng thời áp lực công việc và rối loạn giấc ngủ làm gia tăng hoạt hóa thần kinh giao cảm.",
          "Khám tầm soát sớm giúp bác sĩ lập đường cơ sở (baseline) các chỉ số huyết áp, nhịp tim nghỉ, đường huyết đói và bilan mỡ máu trước khi tổn thương cơ quan đích xuất hiện."
        ]
      },
      {
        id: "cac-xet-nghiem-cot-loi",
        heading: "2. Các hạng mục xét nghiệm & cận lâm sàng cốt lõi",
        paragraphs: [
          "Phác đồ chuẩn tại phòng khám bao gồm đo huyết áp hai tay ở tư thế nghỉ, xét nghiệm máu sau nhịn ăn 8–10 giờ (Cholesterol toàn phần, LDL-C, HDL-C, Triglyceride, HbA1c, Creatinine) và điện tâm đồ ECG 12 chuyển đạo.",
          "Với người có tiền sử gia đình bệnh mạch vành sớm hoặc hút thuốc lá, bác sĩ sẽ chỉ định thêm siêu âm tim Doppler màu và chỉ số vôi hóa mạch vành CAC khi cần."
        ]
      },
      {
        id: "ke-hoach-theo-doi",
        heading: "3. Kế hoạch theo dõi và phòng ngừa cá thể hóa",
        paragraphs: [
          "Sau khi có kết quả, hồ sơ bệnh án điện tử sẽ tổng hợp điểm nguy cơ tim mạch 10 năm và đề xuất lịch tái khám, chế độ dinh dưỡng giảm natri (< 2g/ngày) cùng ngưỡng theo dõi tại nhà.",
          "Bệnh nhân có thể đồng bộ kết quả đo huyết áp tại nhà trực tiếp trên Sổ khám bệnh điện tử để bác sĩ hiệu chỉnh phác đồ kịp thời."
        ]
      }
    ]
  },
  {
    slug: "kiem-soat-duong-huyet-va-hba1c-an-toan",
    category: "Nội tiết",
    title: "Hiểu đúng về chỉ số HbA1c và chiến lược ổn định đường huyết không tụt đường",
    excerpt:
      "Cách đọc bảng chỉ số đường huyết lúc đói, sau ăn 2 giờ và HbA1c để phòng ngừa biến chứng vi mạch.",
    publishedAt: "14/05/2026",
    readTime: "6 phút đọc",
    doctorName: "BS. CKI Nguyễn Thanh Lan",
    doctorTitle: "Chuyên khoa Nội tổng quát & Nội tiết",
    doctorInitials: "TL",
    coverMetrics: [
      { value: "< 5.7%", label: "HbA1c bình thường" },
      { value: "3.9–5.5", label: "Đường huyết đói (mmol/L)" },
      { value: "3 tháng", label: "Chu kỳ xét nghiệm HbA1c" }
    ],
    keyTakeaways: [
      "HbA1c phản ánh mức đường huyết trung bình trong 8–12 tuần gần nhất, không bị nhiễu bởi một bữa ăn đơn lẻ.",
      "Ăn rau xanh và đạm trước tinh bột giúp giảm đỉnh đường huyết sau ăn lên đến 30%.",
      "Luôn mang theo nguồn đường hấp thu nhanh (15g) nếu đang sử dụng thuốc hạ đường huyết."
    ],
    clinicalQuote: {
      text: "Kiểm soát đái tháo đường bền vững không phải là nhịn ăn cực đoan, mà là giữ đường huyết dao động trong biên độ hẹp và an toàn.",
      attribution: "BS. CKI Nguyễn Thanh Lan — Khoa Nội tiết"
    },
    sections: [
      {
        id: "y-nghia-hba1c",
        heading: "1. HbA1c khác gì so với đường huyết mao mạch sáng sớm?",
        paragraphs: [
          "Đường huyết mao mạch chỉ phản ánh nồng độ glucose tại thời điểm lấy mẫu. Ngược lại, HbA1c đo tỷ lệ hemoglobin gắn glucose, phản ánh bức tranh đường huyết liên tục trong suốt 3 tháng.",
          "Người có tiền đái tháo đường (HbA1c từ 5.7% đến 6.4%) hoàn toàn có khả năng đưa chỉ số về ngưỡng an toàn thông qua điều chỉnh dinh dưỡng và vận động."
        ]
      },
      {
        id: "nguyen-tac-bua-an",
        heading: "2. Nguyên tắc đĩa ăn cân bằng cho người rối loạn dung nạp đường",
        paragraphs: [
          "Chia đĩa ăn theo tỷ lệ 1/2 rau không tinh bột, 1/4 đạm nạc (cá, ức gà, đậu phụ) và 1/4 tinh bột hấp thu chậm (gạo lứt, yến mạch, khoai lang).",
          "Đi bộ nhẹ 15 phút ngay sau bữa tối giúp cơ bắp tiêu thụ glucose trực tiếp mà không gây áp lực lớn lên tuyến tụy."
        ]
      }
    ]
  },
  {
    slug: "thuc-don-khang-viem-va-can-bang-vi-chat",
    category: "Dinh dưỡng",
    title: "Xây dựng thực đơn kháng viêm chuẩn y khoa cho người làm việc văn phòng",
    excerpt:
      "Bổ sung Omega-3, chất xơ hòa tan và vi chất thiết yếu giúp cải thiện chuyển hóa và giảm mệt mỏi mãn tính.",
    publishedAt: "10/05/2026",
    readTime: "5 phút đọc",
    doctorName: "ThS. BS. Lê Minh Châu",
    doctorTitle: "Chuyên khoa Dinh dưỡng lâm sàng",
    doctorInitials: "MC",
    coverMetrics: [
      { value: "25–30g", label: "Chất xơ mục tiêu mỗi ngày" },
      { value: "2L+", label: "Nước lọc & điện giải" },
      { value: "3 bữa", label: "Nhịp ăn ổn định chuyển hóa" }
    ],
    keyTakeaways: [
      "Ưu tiên chất béo không bão hòa đơn và Omega-3 từ cá biển, dầu ô liu và hạt óc chó.",
      "Hạn chế đường tinh luyện dưới 25g/ngày để giảm phản ứng viêm mức độ thấp.",
      "Kiểm tra Vitamin D3, Ferritin và Vitamin B12 định kỳ nếu thường xuyên mệt mỏi."
    ],
    clinicalQuote: {
      text: "Thực đơn tốt nhất là thực đơn bạn có thể duy trì tự nhiên mỗi ngày mà không cảm thấy bị áp lực hay thiếu hụt năng lượng.",
      attribution: "ThS. BS. Lê Minh Châu — Khoa Dinh dưỡng"
    },
    sections: [
      {
        id: "viem-man-tinh",
        heading: "1. Dấu hiệu cơ thể đang rơi vào trạng thái viêm âm ỉ",
        paragraphs: [
          "Ngủ đủ giờ nhưng vẫn uể oải, đầy hơi sau ăn, tăng mỡ nội tạng và đau mỏi vai gáy kéo dài là những tín hiệu sớm của mất cân bằng dinh dưỡng.",
          "Việc cắt giảm đột ngột tinh bột thường gây mất cơ và phản tác dụng; thay vào đó cần tối ưu chất lượng từng nhóm chất."
        ]
      },
      {
        id: "thuc-don-mau",
        heading: "2. Gợi ý phân bổ vi chất trong 7 ngày",
        paragraphs: [
          "Duy trì tối thiểu 2 bữa cá béo mỗi tuần, kết hợp 400g rau lá xanh và quả mọng ít ngọt giúp cung cấp polyphenol tự nhiên.",
          "Đặt lịch tư vấn 1-1 với bác sĩ dinh dưỡng để xây dựng thực đơn theo kết quả xét nghiệm InBody và bilan máu cá nhân."
        ]
      }
    ]
  },
  {
    slug: "lich-kham-thai-va-tiem-chung-cho-me-bau",
    category: "Mẹ & Bé",
    title: "8 mốc khám thai quan trọng và lịch tiêm phòng không thể bỏ lỡ trong thai kỳ",
    excerpt:
      "Tổng hợp đầy đủ các mốc siêu âm hình thái, sàng lọc trước sinh NIPT và xét nghiệm dung nạp đường thai kỳ.",
    publishedAt: "06/05/2026",
    readTime: "8 phút đọc",
    doctorName: "BS. CKII Phạm Thu Hà",
    doctorTitle: "Trưởng khoa Sản & Chăm sóc Mẹ Bé",
    doctorInitials: "TH",
    coverMetrics: [
      { value: "8 mốc", label: "Khám thai tiêu chuẩn WHO" },
      { value: "11–13w6d", label: "Đo độ mờ da gáy & NIPT" },
      { value: "24–28w", label: "Sàng lọc tiểu đường thai kỳ" }
    ],
    keyTakeaways: [
      "Mốc 11–13 tuần 6 ngày là thời điểm vàng đo độ mờ da gáy và xét nghiệm sàng lọc lệch bội.",
      "Siêu âm hình thái 4D ở tuần 20–24 giúp đánh giá cấu trúc tim, não và các cơ quan của thai nhi.",
      "Tuần 24–28 bắt buộc làm nghiệm pháp dung nạp glucose đường uống (OGTT) 75g."
    ],
    clinicalQuote: {
      text: "Theo dõi thai kỳ bài bản theo từng mốc tuần tuổi giúp mẹ bầu an tâm tuyệt đối và xử trí sớm mọi yếu tố nguy cơ.",
      attribution: "BS. CKII Phạm Thu Hà — Khoa Sản"
    },
    sections: [
      {
        id: "tam-ca-nguyet-1",
        heading: "1. Tam cá nguyệt thứ nhất: Xác nhận tim thai và sàng lọc sớm",
        paragraphs: [
          "Ngay khi trễ kinh 1–2 tuần, mẹ bầu nên khám xác định vị trí túi thai và bổ sung acid folic 400–800 mcg/ngày.",
          "Từ tuần 10 trở đi có thể thực hiện xét nghiệm NIPT an toàn cho mẹ và bé để đánh giá nguy cơ bất thường nhiễm sắc thể."
        ]
      },
      {
        id: "tam-ca-nguyet-2-3",
        heading: "2. Tam cá nguyệt 2 & 3: Hình thái thai nhi và tiêm phòng",
        paragraphs: [
          "Mẹ bầu cần tiêm phòng uốn ván (VAT) và vắc xin ho gà – bạch hầu – uốn ván (Tdap) theo chỉ định bác sĩ sản khoa.",
          "Từ tuần 36 trở đi, lịch khám chuyển sang hàng tuần để theo dõi nhịp tim thai (CTG) và ngôi thai chuẩn bị sinh."
        ]
      }
    ]
  },
  {
    slug: "cham-soc-giac-ngu-va-suc-khoe-tam-than",
    category: "Tâm lý",
    title: "Rối loạn giấc ngủ do căng thẳng kéo dài: Khi nào cần gặp chuyên gia tâm lý?",
    excerpt:
      "Nhận diện sớm dấu hiệu kiệt sức tinh thần, rối loạn lo âu và phương pháp vệ sinh giấc ngủ dựa trên liệu pháp CBT-I.",
    publishedAt: "02/05/2026",
    readTime: "6 phút đọc",
    doctorName: "ThS. BS. Đặng Quang Minh",
    doctorTitle: "Chuyên khoa Tâm thần & Tâm lý lâm sàng",
    doctorInitials: "QM",
    coverMetrics: [
      { value: "7–8 giờ", label: "Thời lượng ngủ phục hồi" },
      { value: "< 20 phút", label: "Thời gian đi vào giấc ngủ" },
      { value: "4 tuần", label: "Cải thiện rõ với CBT-I" }
    ],
    keyTakeaways: [
      "Mất ngủ kéo dài trên 3 đêm/tuần trong hơn 1 tháng cần được thăm khám chuyên khoa thay vì tự ý dùng thuốc an thần.",
      "Ánh sáng xanh và làm việc trên giường làm não bộ mất phản xạ gắn giường ngủ với sự thư giãn.",
      "Liệu pháp nhận thức hành vi cho chứng mất ngủ (CBT-I) là lựa chọn đầu tay được quốc tế khuyến cáo."
    ],
    clinicalQuote: {
      text: "Giấc ngủ chất lượng là nền tảng của miễn dịch thần kinh. Đừng ngại tìm kiếm hỗ trợ chuyên môn khi căng thẳng vượt ngưỡng tự điều chỉnh.",
      attribution: "ThS. BS. Đặng Quang Minh — Khoa Tâm lý"
    },
    sections: [
      {
        id: "phan-biet-mat-ngu",
        heading: "1. Phân biệt mất ngủ thoáng qua và mất ngủ mạn tính",
        paragraphs: [
          "Căng thẳng cấp tính thường gây khó ngủ trong vài ngày và tự hồi phục khi nguyên nhân qua đi.",
          "Khi tình trạng thức giấc giữa đêm, mệt mỏi ban ngày và cáu gắt kéo dài trên 4 tuần, bạn nên trao đổi trực tiếp với bác sĩ tâm lý lâm sàng."
        ]
      },
      {
        id: "ve-sinh-giac-ngu",
        heading: "2. 4 nguyên tắc vệ sinh giấc ngủ thực hành ngay tối nay",
        paragraphs: [
          "Cố định giờ thức dậy mỗi sáng kể cả cuối tuần, giữ nhiệt độ phòng 25–26°C và ngưng caffeine ít nhất 8 giờ trước giờ ngủ.",
          "Nếu nằm quá 20 phút chưa ngủ được, hãy rời giường đọc sách nhẹ dưới ánh sáng ấm thay vì nhìn đồng hồ."
        ]
      }
    ]
  },
  {
    slug: "goi-tam-soat-suc-khoe-tong-quat-hang-nam",
    category: "Tầm soát định kỳ",
    title: "Danh mục khám sức khỏe tổng quát định kỳ theo từng độ tuổi (20, 30, 40, 50+)",
    excerpt:
      "Lựa chọn đúng xét nghiệm máu, chẩn đoán hình ảnh và tầm soát ung thư giúp tối ưu chi phí và không bỏ sót bệnh lý tiềm ẩn.",
    publishedAt: "28/04/2026",
    readTime: "7 phút đọc",
    doctorName: "BS. CKI Nguyễn Thanh Lan",
    doctorTitle: "Chuyên khoa Nội tổng quát",
    doctorInitials: "TL",
    coverMetrics: [
      { value: "1 năm/lần", label: "Tần suất khám khuyến nghị" },
      { value: "18 chỉ số", label: "Hồ sơ cận lâm sàng chuẩn" },
      { value: "90 phút", label: "Hoàn tất quy trình khám" }
    ],
    keyTakeaways: [
      "Độ tuổi 20–30 tập trung vào huyết học, chức năng gan thận, viêm gan B/C và sức khỏe sinh sản.",
      "Từ tuổi 40 cần bổ sung tầm soát tuyến giáp, mật độ xương, nội soi tiêu hóa hoặc chụp nhũ ảnh/PSA tùy giới tính.",
      "Lưu trữ toàn bộ chỉ số qua từng năm giúp phát hiện xu hướng bất thường ngay cả khi kết quả vẫn trong vùng tham chiếu."
    ],
    clinicalQuote: {
      text: "Khám tổng quát giá trị nhất không phải là làm thật nhiều xét nghiệm đắt tiền, mà là làm đúng hạng mục phù hợp với tuổi và tiền sử gia đình của bạn.",
      attribution: "BS. CKI Nguyễn Thanh Lan — Khoa Nội tổng quát"
    },
    sections: [
      {
        id: "theo-do-tuoi",
        heading: "1. Tùy chỉnh hạng mục theo từng thập kỷ tuổi đời",
        paragraphs: [
          "Người trẻ 20–30 tuổi thường chủ quan bỏ qua men gan, acid uric và chức năng thận. Đây là giai đoạn dễ phát hiện sớm gan nhiễm mỡ do lối sống.",
          "Từ tuổi 45 trở đi, tầm soát ung thư đại trực tràng, phổi liều thấp (nếu có nguy cơ) và đánh giá loãng xương trở thành ưu tiên."
        ]
      },
      {
        id: "chuan-bi-truoc-kham",
        heading: "2. Chuẩn bị trước buổi khám tổng quát",
        paragraphs: [
          "Nhịn ăn sáng 8 tiếng (chỉ uống nước lọc), mang theo danh sách thuốc đang dùng và kết quả khám năm trước.",
          "Kết quả xét nghiệm được trả tự động lên Sổ khám bệnh kèm nhận xét chi tiết của bác sĩ phụ trách."
        ]
      }
    ]
  }
];

export type FaqCategoryIconKey = "calendar" | "credit-card" | "stethoscope" | "book-heart" | "file-text" | "shield";

export type FaqCategoryItem = {
  id: string;
  label: string;
  icon: FaqCategoryIconKey;
};

export type FaqEntry = {
  id: string;
  categoryId: string;
  question: string;
  answer: string;
};

export const defaultFaqCategories: readonly FaqCategoryItem[] = [
  { id: "booking", label: "Đặt lịch & Tiếp đón", icon: "calendar" },
  { id: "pricing", label: "Chi phí & Bảo hiểm", icon: "credit-card" },
  { id: "services", label: "Dịch vụ & Xét nghiệm", icon: "stethoscope" },
  { id: "portal", label: "Sổ khám bệnh điện tử", icon: "book-heart" },
  { id: "records", label: "Hồ sơ & Đơn thuốc", icon: "file-text" },
  { id: "safety", label: "Bảo mật & Quy định", icon: "shield" }
];

export const defaultFaqEntries: readonly FaqEntry[] = [
  {
    id: "faq-1",
    categoryId: "booking",
    question: "Tôi cần đặt lịch khám trước bao lâu và có cần đăng nhập tài khoản không?",
    answer:
      "Bạn có thể đặt lịch trực tuyến bất cứ lúc nào chỉ trong 60 giây mà KHÔNG cần tạo tài khoản hay đặt cọc. Hệ thống xác nhận mã lịch hẹn ngay lập tức."
  },
  {
    id: "faq-2",
    categoryId: "booking",
    question: "Nếu bận đột xuất, tôi có thể đổi giờ hoặc hủy lịch hẹn trực tuyến không?",
    answer:
      "Có. Bạn chỉ cần mở Sổ khám bệnh, vào mục Lịch hẹn và chọn 'Đổi lịch' hoặc 'Hủy lịch' trước giờ hẹn tối thiểu 2 giờ, hoặc gọi hotline phòng khám để được hỗ trợ ngay."
  },
  {
    id: "faq-3",
    categoryId: "pricing",
    question: "Phòng khám có áp dụng BHYT và bảo lãnh viện phí bảo hiểm tư nhân không?",
    answer:
      "Phòng khám hỗ trợ thanh toán BHYT đúng tuyến/trái tuyến theo quy định hiện hành và liên kết bảo lãnh trực tiếp với hơn 20 hãng bảo hiểm sức khỏe tư nhân (Bảo Việt, PVI, Liberty, Manulife...)."
  },
  {
    id: "faq-4",
    categoryId: "pricing",
    question: "Bảng giá niêm yết đã bao gồm chi phí xét nghiệm phát sinh chưa?",
    answer:
      "Chi phí khám chuyên khoa được niêm yết minh bạch trên trang Bảng giá. Mọi xét nghiệm hoặc chẩn đoán hình ảnh phát sinh đều được bác sĩ tư vấn và báo giá rõ ràng trước khi thực hiện."
  },
  {
    id: "faq-5",
    categoryId: "services",
    question: "Trước khi xét nghiệm máu tổng quát tôi cần nhịn ăn bao lâu?",
    answer:
      "Bạn nên nhịn ăn từ 8–10 giờ trước khi lấy máu (đặc biệt với các chỉ số đường huyết đói và bilan mỡ máu). Bạn vẫn có thể uống nước lọc bình thường."
  },
  {
    id: "faq-6",
    categoryId: "services",
    question: "Bao lâu thì có kết quả xét nghiệm và chẩn đoán hình ảnh?",
    answer:
      "Xét nghiệm huyết học và sinh hóa cơ bản có kết quả sau 45–60 phút. Các xét nghiệm chuyên sâu được trả trong 24 giờ và thông báo trực tiếp trên Sổ khám bệnh điện tử."
  },
  {
    id: "faq-7",
    categoryId: "portal",
    question: "Sổ khám bệnh điện tử dùng để làm gì và kích hoạt như thế nào?",
    answer:
      "Sổ khám bệnh giúp bạn xem kết quả xét nghiệm, đơn thuốc, đổi/hủy lịch hẹn và nhắn tin bác sĩ. Chọn 'Sổ khám bệnh', nhấn 'Đăng ký' và nhập mã OTP 6 chữ số để kích hoạt."
  },
  {
    id: "faq-8",
    categoryId: "portal",
    question: "Tôi có thể nhắn tin hỏi bác sĩ sau khi đã về nhà không?",
    answer:
      "Có. Trong mục Tin nhắn của Sổ khám bệnh, bạn có thể gửi câu hỏi theo dõi sau khám hoặc phản hồi tác dụng phụ thuốc trực tiếp tới bác sĩ điều trị."
  },
  {
    id: "faq-9",
    categoryId: "records",
    question: "Tôi có thể xem lại đơn thuốc và chỉ số xét nghiệm cũ ở đâu?",
    answer:
      "Toàn bộ lịch sử khám, đơn thuốc điện tử và chỉ số xét nghiệm qua các lần khám đều được lưu trữ có hệ thống trong mục 'Kết quả xét nghiệm' và 'Tổng quan' trên Sổ khám bệnh."
  },
  {
    id: "faq-10",
    categoryId: "safety",
    question: "Thông tin bệnh án của tôi được bảo mật như thế nào?",
    answer:
      "Dữ liệu y tế được mã hóa riêng biệt cho từng phòng khám, phân quyền truy cập nghiêm ngặt và tuân thủ Nghị định 13/2023/NĐ-CP về bảo vệ dữ liệu cá nhân."
  }
];

export type AboutTimelineMilestone = {
  year: string;
  title: string;
  description: string;
};

export const defaultAboutMilestones: readonly AboutTimelineMilestone[] = [
  {
    year: "2014",
    title: "Thành lập phòng khám đa khoa đầu tiên",
    description: "Khởi đầu với 3 chuyên khoa Nội, Nhi và Xét nghiệm chuẩn hóa tại Quận 1."
  },
  {
    year: "2016",
    title: "Đạt chứng nhận quản lý chất lượng ISO 9001",
    description: "Chuẩn hóa quy trình tiếp đón không chờ đợi và kiểm soát nhiễm khuẩn."
  },
  {
    year: "2018",
    title: "Mở rộng Trung tâm Tim mạch & Chẩn đoán hình ảnh",
    description: "Đầu tư hệ thống siêu âm Doppler 4D, ECG gắng sức và xét nghiệm tự động."
  },
  {
    year: "2020",
    title: "Ra mắt Bệnh án điện tử & Tư vấn bác sĩ từ xa",
    description: "Số hóa 100% hồ sơ khám, kê đơn điện tử và hỗ trợ theo dõi sức khỏe trực tuyến."
  },
  {
    year: "2023",
    title: "Đạt mốc 200.000+ lượt khám an toàn",
    description: "Mở rộng mạng lưới bảo lãnh viện phí với hơn 20 đối tác bảo hiểm."
  },
  {
    year: "2025",
    title: "Nền tảng phòng khám số toàn diện",
    description: "Kết nối liền mạch từ đặt lịch nhanh 60 giây không cần đăng nhập đến Sổ khám bệnh thời gian thực."
  }
];

export const defaultAboutValues = [
  { code: "01", title: "Chính xác y khoa", detail: "Mọi chẩn đoán và phác đồ dựa trên bằng chứng lâm sàng cập nhật." },
  { code: "02", title: "Tận tâm lắng nghe", detail: "Dành đủ thời gian giải thích cặn kẽ từng chỉ số cho người bệnh." },
  { code: "03", title: "Minh bạch chi phí", detail: "Công khai bảng giá dịch vụ, xét nghiệm và quyền lợi bảo hiểm trước khi thực hiện." },
  { code: "04", title: "An toàn dữ liệu", detail: "Bảo vệ tuyệt đối quyền riêng tư và hồ sơ sức khỏe cá nhân." },
  { code: "05", title: "Cải tiến liên tục", detail: "Ứng dụng công nghệ giảm thời gian chờ xuống dưới 10 phút." }
] as const;

export type PricingTier = {
  id: string;
  name: string;
  badge?: string;
  description: string;
  monthlyPriceVnd: number;
  annualPriceVnd: number;
  highlighted?: boolean;
  ctaLabel: string;
  features: string[];
};

export const defaultPricingTiers: readonly PricingTier[] = [
  {
    id: "starter",
    name: "Gói Cơ bản",
    description: "Phù hợp khám sức khỏe cá nhân định kỳ hằng năm.",
    monthlyPriceVnd: 350000,
    annualPriceVnd: 290000,
    ctaLabel: "Chọn Gói Cơ bản",
    features: [
      "Khám Nội tổng quát với bác sĩ chuyên khoa",
      "Đo huyết áp, BMI & tư vấn chỉ số sinh tồn",
      "Công thức máu 18 thông số & đường huyết đói",
      "Trả kết quả trực tuyến trên Sổ khám bệnh"
    ]
  },
  {
    id: "standard",
    name: "Gói Tiêu chuẩn",
    badge: "PHỔ BIẾN NHẤT",
    description: "Tầm soát toàn diện tim mạch, chuyển hóa và chức năng cơ quan.",
    monthlyPriceVnd: 890000,
    annualPriceVnd: 740000,
    highlighted: true,
    ctaLabel: "Đặt Gói Tiêu chuẩn",
    features: [
      "Tất cả quyền lợi của Gói Cơ bản",
      "Bilan mỡ máu đầy đủ, men gan (AST/ALT), chức năng thận",
      "Điện tâm đồ ECG 12 chuyển đạo & Siêu âm bụng tổng quát",
      "Tư vấn 1-1 đọc kết quả và lộ trình dinh dưỡng cá nhân",
      "Ưu tiên khung giờ khám không chờ đợi"
    ]
  },
  {
    id: "premium",
    name: "Gói Chuyên sâu",
    description: "Chăm sóc toàn diện dành cho gia đình & tầm soát sớm đa chuyên khoa.",
    monthlyPriceVnd: 1850000,
    annualPriceVnd: 1550000,
    ctaLabel: "Chọn Gói Chuyên sâu",
    features: [
      "Tất cả quyền lợi của Gói Tiêu chuẩn",
      "Siêu âm tim Doppler, tuyến giáp & X-quang ngực thẳng",
      "Tầm soát chỉ số HbA1c, acid uric & dấu ấn ung thư cơ bản",
      "Nhắn tin theo dõi trực tiếp với bác sĩ trong 30 ngày",
      "Hỗ trợ lấy mẫu xét nghiệm tại nhà nội thành"
    ]
  }
];

export const defaultPricingComparisonRows = [
  {
    feature: "Khám lâm sàng chuyên khoa Nội",
    starter: "1 lượt",
    standard: "1 lượt + tái khám",
    premium: "Không giới hạn 30 ngày"
  },
  {
    feature: "Xét nghiệm máu & sinh hóa",
    starter: "Cơ bản (8 chỉ số)",
    standard: "Mở rộng (18 chỉ số)",
    premium: "Chuyên sâu (32 chỉ số)"
  },
  {
    feature: "Chẩn đoán hình ảnh (Siêu âm / ECG)",
    starter: "Không bao gồm",
    standard: "ECG + Siêu âm bụng",
    premium: "ECG + Tim + Bụng + Tuyến giáp"
  },
  {
    feature: "Theo dõi bác sĩ qua Sổ khám bệnh",
    starter: "Xem kết quả trực tuyến",
    standard: "Tư vấn đọc kết quả",
    premium: "Nhắn tin trực tiếp 30 ngày"
  },
  {
    feature: "Ưu tiên tiếp đón & bảo lãnh BHYT/BH tư",
    starter: "Tiêu chuẩn",
    standard: "Ưu tiên khung giờ",
    premium: "Phòng chờ riêng & lấy mẫu tại nhà"
  }
] as const;

export function getCmsSectionText(
  page: WebsitePage | null | undefined,
  sectionKey: string,
  field: string,
  fallback: string
): string {
  const sec = page?.sections.find((s) => s.sectionKey === sectionKey);
  const val = sec?.content?.[field];
  return typeof val === "string" && val.trim() !== "" ? val.trim() : fallback;
}

export function extractDynamicBlogArticles(
  page: WebsitePage | null | undefined,
  staff: readonly StaffMember[]
): BlogArticle[] {
  const cmsSections = page?.sections ?? [];
  const parsedFromCms: BlogArticle[] = [];

  for (const sec of cmsSections) {
    if (!sec.content?.title || !sec.content?.excerpt) {
      continue;
    }
    const categoryRaw = sec.content.category;
    const category: BlogArticle["category"] =
      categoryRaw && blogCategories.includes(categoryRaw as BlogCategory) && categoryRaw !== "Tất cả"
        ? (categoryRaw as BlogArticle["category"])
        : "Tầm soát định kỳ";
    const slug = sec.content.slug || sec.sectionKey;
    const doctorName = sec.content.doctorName || staff[0]?.fullName || "BS. CKI Nguyễn Thanh Lan";
    parsedFromCms.push({
      slug,
      category,
      title: sec.content.title,
      excerpt: sec.content.excerpt,
      publishedAt: sec.content.publishedAt || "18/05/2026",
      readTime: sec.content.readTime || "5 phút đọc",
      doctorName,
      doctorTitle: sec.content.doctorTitle || "Bác sĩ chuyên khoa",
      doctorInitials: doctorName.split(/\s+/).slice(-2).map((p) => p[0] ?? "").join("").toUpperCase() || "BS",
      featured: sec.content.featured === "true",
      coverMetrics: [
        { value: sec.content.metric1Value || "98%", label: sec.content.metric1Label || "Độ hài lòng" },
        { value: sec.content.metric2Value || "60 phút", label: sec.content.metric2Label || "Thời gian tầm soát" },
        { value: sec.content.metric3Value || "24/7", label: sec.content.metric3Label || "Theo dõi online" }
      ],
      keyTakeaways: [
        sec.content.takeaway1 || sec.content.excerpt,
        sec.content.takeaway2 || "Đặt lịch khám định kỳ để theo dõi xu hướng chỉ số sức khỏe."
      ],
      clinicalQuote: {
        text: sec.content.quote || sec.content.excerpt,
        attribution: doctorName
      },
      sections: [
        {
          id: "noi-dung-chinh",
          heading: sec.content.heading1 || "Tổng quan chuyên môn",
          paragraphs: [sec.content.body || sec.content.excerpt]
        }
      ]
    });
  }

  return parsedFromCms.length > 0 ? parsedFromCms : [...defaultBlogArticles];
}

export function extractDynamicFaqEntries(page: WebsitePage | null | undefined): FaqEntry[] {
  const cmsSections = page?.sections ?? [];
  const parsed: FaqEntry[] = [];
  for (const sec of cmsSections) {
    if (!sec.content?.question || !sec.content?.answer) {
      continue;
    }
    parsed.push({
      id: sec.sectionKey,
      categoryId: sec.content.categoryId || "booking",
      question: sec.content.question,
      answer: sec.content.answer
    });
  }

  return parsed.length > 0 ? parsed : [...defaultFaqEntries];
}

export function resolveClinicBrandInfo(settings: WebsiteSettings | null | undefined) {
  const rawTitle = settings?.seoMeta.title?.trim() || "";
  const brandName =
    !rawTitle || rawTitle.toLowerCase() === "demo clinic" || rawTitle.toLowerCase().includes("smoke clinic")
      ? "Phòng khám Đa khoa An Tâm"
      : rawTitle;
  const rawAddress = settings?.contactInfo.address?.trim() || "";
  const address =
    !rawAddress || rawAddress.toLowerCase().includes("123 clinic street")
      ? "128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
      : rawAddress;

  return {
    brandName,
    logoUrl: settings?.logoUrl ?? null,
    phone: settings?.contactInfo.phone || "1900 6868",
    email: settings?.contactInfo.email || "lienhe@antamclinic.vn",
    address
  };
}

export function formatVndCurrency(amount: number): string {
  if (!Number.isFinite(amount) || amount <= 0) {
    return "Liên hệ";
  }
  return `${new Intl.NumberFormat("vi-VN").format(Math.round(amount))} ₫`;
}

export function mapActiveCatalogServices(services: readonly ClinicService[]) {
  return services.filter((s) => s.status === "active");
}

export type BlogArtworkVariant =
  | "cardiology"
  | "endocrine"
  | "nutrition"
  | "maternity"
  | "mental"
  | "checkup";

export function resolveBlogArtworkVariant(category: BlogArticle["category"] | string): BlogArtworkVariant {
  switch (category) {
    case "Tim mạch":
      return "cardiology";
    case "Nội tiết":
      return "endocrine";
    case "Dinh dưỡng":
      return "nutrition";
    case "Mẹ & Bé":
      return "maternity";
    case "Tâm lý":
      return "mental";
    default:
      return "checkup";
  }
}

export function resolveDoctorPortraitTone(seed: string): "teal" | "sky" | "emerald" | "violet" | "amber" | "rose" {
  const lower = seed
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/gi, "d")
    .toLowerCase();
  if (lower.includes("tim") || lower.includes("san") || lower.includes("me")) return "rose";
  if (lower.includes("nhi") || lower.includes("dinh duong")) return "emerald";
  if (lower.includes("da lieu") || lower.includes("noi tiet")) return "amber";
  if (lower.includes("rang") || lower.includes("nha") || lower.includes("tam ly")) return "violet";
  if (lower.includes("hinh anh") || lower.includes("sieu am") || lower.includes("tai mui hong")) return "sky";
  return "teal";
}

export function canonicalizeVietnameseSpecialty(raw: string | null | undefined): string {
  const trimmed = (raw ?? "").trim();
  if (!trimmed) return "Nội tổng quát";

  const key = trimmed
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/gi, "d")
    .toLowerCase()
    .replace(/\s+/g, " ");

  if (key.includes("chan doan hinh anh") || key === "imaging" || key.includes("sieu am") || key.includes("x-quang")) {
    return "Chẩn đoán hình ảnh";
  }
  if (key.includes("da lieu") || key === "dermatology" || key.includes("soi da")) {
    return "Da liễu";
  }
  if (key.includes("rang ham mat") || key.includes("nha khoa") || key === "dental") {
    return "Răng hàm mặt";
  }
  if (key.includes("tim mach") || key === "cardiology") {
    return "Tim mạch";
  }
  if (key.includes("nhi khoa") || key === "nhi" || key === "pediatrics") {
    return "Nhi khoa";
  }
  if (key.includes("dinh duong") || key === "nutrition") {
    return "Dinh dưỡng";
  }
  if (key.includes("xet nghiem") || key.includes("sinh hoa") || key === "laboratory") {
    return "Xét nghiệm";
  }
  if (key.includes("vat ly tri lieu") || key.includes("phuc hoi") || key === "rehabilitation") {
    return "Vật lý trị liệu";
  }
  if (key.includes("san phu") || key.includes("san khoa") || key.includes("phu khoa") || key.includes("me & be") || key.includes("me be")) {
    return "Sản phụ khoa";
  }
  if (key.includes("tai mui hong") || key === "tmh") {
    return "Tai Mũi Họng";
  }
  if (key.includes("nhan khoa") || key === "mat") {
    return "Nhãn khoa";
  }
  if (key.includes("noi tiet")) {
    return "Nội tiết";
  }
  if (key.includes("tam ly") || key.includes("tam than")) {
    return "Tâm lý";
  }
  if (
    key.includes("noi tong quat")
    || key.includes("noi khoa")
    || key.includes("bac si da khoa")
    || key.includes("kham tong quat")
    || key === "general"
  ) {
    return "Nội tổng quát";
  }
  if (key.includes("chuyen khoa sau") || key === "specialist" || key === "other" || key === "chuyen khoa") {
    return "Chuyên khoa sâu";
  }

  return trimmed;
}
