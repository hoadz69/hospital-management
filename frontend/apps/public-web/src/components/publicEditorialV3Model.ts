import type { ClinicService, StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";

export type BlogCategory =
  | "Tất cả"
  | "Khúc xạ & Ortho-K"
  | "Phẫu thuật Phaco"
  | "Khô mắt & Giác mạc"
  | "Võng mạc & Glaucoma"
  | "Nhãn nhi"
  | "Tầm soát thị lực";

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
  "Khúc xạ & Ortho-K",
  "Phẫu thuật Phaco",
  "Khô mắt & Giác mạc",
  "Võng mạc & Glaucoma",
  "Nhãn nhi",
  "Tầm soát thị lực"
];

export const defaultBlogArticles: readonly BlogArticle[] = [
  {
    slug: "kiem-soat-can-thi-hoc-duong-ortho-k",
    category: "Khúc xạ & Ortho-K",
    title: "Kiểm soát cận thị học đường bằng kính Ortho-K: Độ tuổi vàng và quy trình đeo an toàn",
    excerpt:
      "Kính áp tròng cứng thấm khí đeo ban đêm giúp định hình nhẹ nhàng bề mặt giác mạc, hạn chế tăng độ cận lên đến 50–60% ở trẻ từ 7–18 tuổi.",
    publishedAt: "18/05/2026",
    readTime: "7 phút đọc",
    doctorName: "BS. CKII Nguyễn Minh Quang",
    doctorTitle: "Giám đốc chuyên môn Nhãn khoa · 18 năm kinh nghiệm",
    doctorInitials: "MQ",
    featured: true,
    coverMetrics: [
      { value: "50–60%", label: "Giảm tốc độ tăng độ cận" },
      { value: "6–8 giờ", label: "Thời gian đeo khi ngủ" },
      { value: "7–18 tuổi", label: "Giai đoạn vàng kiểm soát" }
    ],
    keyTakeaways: [
      "Đo bản đồ giác mạc (Pentacam/Topography) và chiều dài trục nhãn cầu là bước bắt buộc trước khi kê kính Ortho-K.",
      "Trẻ có thể sinh hoạt, học tập và chơi thể thao ban ngày với thị lực sáng rõ mà không cần đeo kính gọng.",
      "Tuân thủ vệ sinh kính bằng dung dịch chuyên dụng và tái khám định kỳ 1–3 tháng giúp ngăn ngừa viêm giác mạc."
    ],
    clinicalQuote: {
      text: "Kiểm soát cận thị không chỉ giúp trẻ nhìn rõ hôm nay, mà còn bảo vệ võng mạc khỏi nguy cơ thoái hóa và bong võng mạc do cận thị nặng về sau.",
      attribution: "BS. CKII Nguyễn Minh Quang — Chuyên khoa Khúc xạ & Ortho-K"
    },
    sections: [
      {
        id: "co-che-ortho-k",
        heading: "1. Kính Ortho-K hoạt động như thế nào trong lúc ngủ?",
        paragraphs: [
          "Ortho-K (Orthokeratology) là loại kính áp tròng cứng thấm khí cao, được thiết kế riêng theo độ cong giác mạc của từng mắt. Khi đeo vào ban đêm (6–8 giờ), kính tạo lực ép thủy tĩnh dịu nhẹ làm phẳng tạm thời vùng trung tâm giác mạc.",
          "Sáng hôm sau khi tháo kính, ánh sáng hội tụ đúng trên võng mạc giúp mắt nhìn rõ suốt cả ngày, đồng thời tạo vùng hội tụ ngoại biên giúp làm chậm quá trình dài ra của trục nhãn cầu."
        ]
      },
      {
        id: "quy-trinh-kham-ortho-k",
        heading: "2. Quy trình thăm khám và thiết kế kính chuẩn nhãn khoa",
        paragraphs: [
          "Bệnh nhân được đo khúc xạ có liệt điều tiết, chụp bản đồ giác mạc 3D, đo chiều dài trục nhãn cầu (IOLMaster) và kiểm tra sức khỏe bề mặt nhãn cầu trên sinh hiển vi đèn khe.",
          "Sau khi đặt kính thử và đánh giá độ vừa khít bằng nhuộm Fluorescein, bác sĩ sẽ hướng dẫn phụ huynh và trẻ thực hành thao tác đeo – tháo và vệ sinh kính đạt chuẩn vô khuẩn."
        ]
      },
      {
        id: "lich-tai-kham-ortho-k",
        heading: "3. Lịch theo dõi an toàn sau khi đeo kính",
        paragraphs: [
          "Trẻ cần tái khám sau đêm đầu tiên, sau 1 tuần, 1 tháng và định kỳ mỗi 3 tháng để bác sĩ kiểm tra tình trạng biểu mô giác mạc và tốc độ phát triển trục nhãn cầu.",
          "Toàn bộ bản đồ giác mạc và chỉ số thị lực theo từng mốc thời gian được lưu trữ đầy đủ trên Sổ khám bệnh điện tử."
        ]
      }
    ]
  },
  {
    slug: "phau-thuat-phaco-duc-thuy-tinh-the",
    category: "Phẫu thuật Phaco",
    title: "Phẫu thuật Phaco điều trị đục thủy tinh thể: Khi nào nên mổ và cách chọn kính nội nhãn",
    excerpt:
      "Giải đáp chi tiết về phương pháp tán nhuyễn thủy tinh thể bằng sóng siêu âm không khâu, hồi phục thị lực nhanh chỉ sau 24 giờ.",
    publishedAt: "14/05/2026",
    readTime: "6 phút đọc",
    doctorName: "ThS. BS. Trần Bảo Ngọc",
    doctorTitle: "Chuyên khoa Phẫu thuật Phaco & Bán phần trước",
    doctorInitials: "BN",
    coverMetrics: [
      { value: "10–15 phút", label: "Thời gian phẫu thuật" },
      { value: "2.2 mm", label: "Đường mổ vi phẫu không khâu" },
      { value: "24 giờ", label: "Hồi phục thị lực cơ bản" }
    ],
    keyTakeaways: [
      "Không nên chờ đục thủy tinh thể quá chín mới mổ vì dễ gây tăng nhãn áp thứ phát và kéo dài thời gian phục hồi.",
      "Tùy nhu cầu nhìn xa – trung gian – gần, bác sĩ sẽ tư vấn kính nội nhãn đơn tiêu, chống loạn thị (Toric) hoặc đa tiêu cự.",
      "Đo sinh trắc học nhãn cầu và chụp OCT hoàng điểm trước mổ giúp tiên lượng chính xác thị lực sau phẫu thuật."
    ],
    clinicalQuote: {
      text: "Phẫu thuật Phaco hiện đại nhẹ nhàng, không đau và xuất viện trong ngày. Chọn đúng loại thủy tinh thể nhân tạo phù hợp lối sống quyết định chất lượng thị giác lâu dài.",
      attribution: "ThS. BS. Trần Bảo Ngọc — Chuyên khoa Phẫu thuật Phaco"
    },
    sections: [
      {
        id: "dau-hieu-can-mo-phaco",
        heading: "1. Dấu hiệu nhận biết đục thủy tinh thể cần can thiệp",
        paragraphs: [
          "Nhìn mờ như có lớp sương phủ, chói lóa khi gặp đèn xe ban đêm, màu sắc ngả vàng hoặc phải thay độ kính liên tục là những triệu chứng điển hình của đục thủy tinh thể.",
          "Khi thị lực giảm ảnh hưởng đến đọc sách, lái xe hoặc sinh hoạt hằng ngày, bác sĩ nhãn khoa sẽ chỉ định khám tiền phẫu để đánh giá thời điểm mổ tối ưu."
        ]
      },
      {
        id: "cham-soc-sau-mo-phaco",
        heading: "2. Hướng dẫn chăm sóc mắt sau phẫu thuật Phaco",
        paragraphs: [
          "Người bệnh cần nhỏ thuốc kháng sinh – kháng viêm đúng giờ theo đơn điện tử, đeo kính bảo vệ khi ra ngoài và tránh dụi mắt hoặc để nước bẩn vào mắt trong 2 tuần đầu.",
          "Tái khám đúng lịch 1 ngày, 1 tuần và 1 tháng giúp đảm bảo nhãn áp ổn định và thị lực phục hồi tối đa."
        ]
      }
    ]
  },
  {
    slug: "hoi-chung-kho-mat-van-phong-va-tuyen-meibomius",
    category: "Khô mắt & Giác mạc",
    title: "Hội chứng khô mắt văn phòng & rối loạn tuyến Meibomius: Phác đồ phục hồi bề mặt nhãn cầu",
    excerpt:
      "Nhận diện nguyên nhân gây cay rát, cộm xốn, mờ mắt thoáng qua khi làm việc máy tính trên 6 giờ/ngày và cách điều trị trúng đích.",
    publishedAt: "10/05/2026",
    readTime: "5 phút đọc",
    doctorName: "BS. CKI Lê Hoàng Minh",
    doctorTitle: "Chuyên khoa Giác mạc & Bề mặt nhãn cầu",
    doctorInitials: "HM",
    coverMetrics: [
      { value: "20-20-20", label: "Quy tắc nghỉ mắt chuẩn" },
      { value: "> 10 giây", label: "Thời gian vỡ phim nước mắt" },
      { value: "80%+", label: "Ca khô mắt do tắc tuyến bờ mi" }
    ],
    keyTakeaways: [
      "Tần suất chớp mắt giảm hơn 50% khi tập trung nhìn màn hình khiến lớp dầu phim nước mắt bay hơi nhanh.",
      "Chụp ảnh tuyến Meibomius và đo thời gian vỡ phim nước mắt (NIBUT) giúp phân loại chính xác thể khô mắt.",
      "Ưu tiên nước mắt nhân tạo không chất bảo quản kết hợp chườm ấm vệ sinh bờ mi và liệu pháp IPL khi cần."
    ],
    clinicalQuote: {
      text: "Nhỏ thuốc nhỏ mắt không đúng loại chỉ giảm khó chịu tạm thời. Điều trị khô mắt bền vững cần khôi phục cả lớp nước và lớp lipid bảo vệ từ tuyến bờ mi.",
      attribution: "BS. CKI Lê Hoàng Minh — Chuyên khoa Giác mạc"
    },
    sections: [
      {
        id: "phan-loai-kho-mat",
        heading: "1. Vì sao nhỏ nước mắt nhân tạo mãi vẫn thấy cay rát?",
        paragraphs: [
          "Hơn 80% trường hợp khô mắt văn phòng xuất phát từ rối loạn chức năng tuyến Meibomius (MGD) làm thiếu hụt lớp dầu chống bay hơi, chứ không đơn thuần là thiếu lượng nước mắt.",
          "Việc tự ý dùng thuốc nhỏ mắt có chứa chất co mạch hoặc corticoid kéo dài có thể làm tổn thương biểu mô giác mạc và gây tăng nhãn áp nguy hiểm."
        ]
      },
      {
        id: "phac-do-dieu-tri-kho-mat",
        heading: "2. Phác đồ phục hồi phim nước mắt tại phòng khám",
        paragraphs: [
          "Bác sĩ sẽ kết hợp vệ sinh bờ mi chuyên sâu, làm ấm – khai thông tuyến Meibomius và cá thể hóa loại nước mắt nhân tạo không chất bảo quản theo độ thẩm thấu.",
          "Song song đó, áp dụng quy tắc 20-20-20 (mỗi 20 phút nhìn xa 6 mét trong 20 giây) và giữ độ ẩm phòng làm việc 45–55% giúp duy trì kết quả lâu dài."
        ]
      }
    ]
  },
  {
    slug: "tam-soat-vong-mac-dai-thao-duong-oct",
    category: "Võng mạc & Glaucoma",
    title: "Tầm soát bệnh võng mạc đái tháo đường bằng chụp OCT đáy mắt không xâm lấn",
    excerpt:
      "Phát hiện sớm vi phình mạch, xuất huyết đáy mắt và phù hoàng điểm trước khi thị lực trung tâm bị suy giảm không hồi phục.",
    publishedAt: "06/05/2026",
    readTime: "7 phút đọc",
    doctorName: "BS. CKII Phạm Thị Lan Anh",
    doctorTitle: "Chuyên khoa Dịch kính – Võng mạc",
    doctorInitials: "LA",
    coverMetrics: [
      { value: "10 lớp", label: "Độ phân giải cắt lớp OCT" },
      { value: "10 phút", label: "Hoàn tất chụp đáy mắt" },
      { value: "6–12 tháng", label: "Chu kỳ tầm soát bắt buộc" }
    ],
    keyTakeaways: [
      "Bệnh võng mạc đái tháo đường giai đoạn sớm hầu như không gây đau nhức hay mờ mắt rõ rệt.",
      "Chụp cắt lớp quang học OCT và chụp ảnh màu đáy mắt góc rộng không đau, không dùng tia X, cho hình ảnh vi cấu trúc hoàng điểm.",
      "Phát hiện sớm giúp can thiệp kịp thời bằng kiểm soát đường huyết, laser quang đông hoặc tiêm nội nhãn anti-VEGF."
    ],
    clinicalQuote: {
      text: "Người bệnh đái tháo đường đừng đợi đến khi nhìn mờ mới đi khám mắt. Một lần chụp OCT đáy mắt định kỳ mỗi năm có thể bảo toàn thị lực trọn đời.",
      attribution: "BS. CKII Phạm Thị Lan Anh — Chuyên khoa Võng mạc"
    },
    sections: [
      {
        id: "bien-chung-vong-mac",
        heading: "1. Đường huyết cao ảnh hưởng tới vi mạch võng mạc như thế nào?",
        paragraphs: [
          "Đường huyết tăng kéo dài làm tổn thương thành các mao mạch siêu nhỏ nuôi dưỡng võng mạc, dẫn tới rò rỉ dịch (phù hoàng điểm), thiếu máu cục bộ và hình thành tân mạch dễ vỡ.",
          "Khi xuất huyết dịch kính hoặc co kéo võng mạc xảy ra, quá trình điều trị phức tạp hơn rất nhiều và khó phục hồi thị lực như ban đầu."
        ]
      },
      {
        id: "vai-tro-chup-oct",
        heading: "2. Ưu điểm của chụp cắt lớp võng mạc OCT định kỳ",
        paragraphs: [
          "Công nghệ OCT sử dụng chùm ánh sáng hồng ngoại an toàn để quét mặt cắt từng lớp tế bào võng mạc với độ chính xác đến từng micromet.",
          "Kết quả ảnh đáy mắt được lưu so sánh theo từng năm trên Sổ khám bệnh điện tử giúp bác sĩ đánh giá sát tiến triển điều trị."
        ]
      }
    ]
  },
  {
    slug: "benh-glaucoma-thien-dau-thong-do-nhan-ap",
    category: "Võng mạc & Glaucoma",
    title: "Bệnh Glaucoma (Thiên đầu thống): Kẻ đánh cắp thị lực thầm lặng và cách đo nhãn áp định kỳ",
    excerpt:
      "Vì sao tổn thương dây thần kinh thị giác do tăng nhãn áp diễn tiến âm thầm từ vùng ngoại biên và những ai thuộc nhóm nguy cơ cao?",
    publishedAt: "02/05/2026",
    readTime: "6 phút đọc",
    doctorName: "BS. CKII Phạm Thị Lan Anh",
    doctorTitle: "Chuyên khoa Võng mạc & Glaucoma",
    doctorInitials: "LA",
    coverMetrics: [
      { value: "10–21", label: "Nhãn áp tham chiếu (mmHg)" },
      { value: "40+ tuổi", label: "Mốc tuổi nên tầm soát" },
      { value: "RNFL", label: "Đo độ dày sợi thần kinh thị" }
    ],
    keyTakeaways: [
      "Glaucoma góc mở mạn tính thường không đau mắt, người bệnh chỉ nhận ra khi thị trường ngoại biên đã thu hẹp đáng kể.",
      "Bộ 3 tầm soát Glaucoma chuẩn gồm: Đo nhãn áp, đo thị trường tự động và chụp OCT gai thị (RNFL).",
      "Người trên 40 tuổi, có người thân mắc Glaucoma, cận thị nặng hoặc dùng thuốc chứa corticoid kéo dài cần tầm soát mỗi 6–12 tháng."
    ],
    clinicalQuote: {
      text: "Tổn thương sợi thần kinh thị giác do Glaucoma không thể đảo ngược, nhưng hoàn toàn có thể kiểm soát ổn định nếu phát hiện sớm và tuân thủ nhỏ thuốc đúng giờ.",
      attribution: "BS. CKII Phạm Thị Lan Anh — Chuyên khoa Glaucoma"
    },
    sections: [
      {
        id: "nhan-dien-glaucoma",
        heading: "1. Phân biệt Glaucoma góc đóng cấp và Glaucoma góc mở mạn tính",
        paragraphs: [
          "Glaucoma góc đóng cấp biểu hiện rầm rộ với đau nhức mắt dữ dội, nhức đầu cùng bên, buồn nôn và nhìn đèn có quầng xanh đỏ — đây là cấp cứu nhãn khoa cần xử trí ngay.",
          "Ngược lại, Glaucoma góc mở tiến triển âm thầm trong nhiều năm mà không có triệu chứng cảnh báo rõ ràng cho tới giai đoạn muộn."
        ]
      },
      {
        id: "kiem-soat-glaucoma",
        heading: "2. Quản lý nhãn áp mục tiêu bền vững",
        paragraphs: [
          "Bác sĩ sẽ xác định ngưỡng nhãn áp mục tiêu riêng cho từng mắt, kê phác đồ thuốc nhỏ hạ nhãn áp hoặc laser tạo hình vùng bè (SLT) khi phù hợp.",
          "Bệnh nhân được nhắc lịch nhỏ thuốc và theo dõi biểu đồ nhãn áp dài hạn trực tiếp trên Sổ khám bệnh."
        ]
      }
    ]
  },
  {
    slug: "tam-soat-nhuoc-thi-va-khuc-xa-nhan-nhi",
    category: "Nhãn nhi",
    title: "Tầm soát nhược thị và tật khúc xạ học đường cho trẻ từ 3–15 tuổi",
    excerpt:
      "Phát hiện sớm lệch khúc xạ, lác (lé) và nhược thị trong giai đoạn phát triển thị giác giúp trẻ phục hồi thị lực tối ưu.",
    publishedAt: "28/04/2026",
    readTime: "6 phút đọc",
    doctorName: "ThS. BS. Võ Thảo Vy",
    doctorTitle: "Chuyên khoa Nhãn nhi & Lác – Nhược thị",
    doctorInitials: "TV",
    coverMetrics: [
      { value: "3 tuổi", label: "Mốc khám mắt đầu tiên" },
      { value: "< 8 tuổi", label: "Giai đoạn vàng trị nhược thị" },
      { value: "6 tháng", label: "Chu kỳ kiểm tra khúc xạ" }
    ],
    keyTakeaways: [
      "Trẻ bị lệch độ giữa hai mắt thường không kêu mờ vì mắt khỏe hơn tự bù trừ, rất dễ bỏ sót nhược thị nếu không khám định kỳ.",
      "Dấu hiệu cần đưa trẻ đi khám ngay: nheo mắt khi xem tivi, nghiêng đầu khi đọc chữ, hay dụi mắt hoặc chớp mắt liên tục.",
      "Tăng thời gian hoạt động ngoài trời ít nhất 90–120 phút/ngày giúp giảm đáng kể nguy cơ khởi phát cận thị học đường."
    ],
    clinicalQuote: {
      text: "Đôi mắt trẻ em vẫn đang hoàn thiện đường dẫn truyền thị giác đến năm 8 tuổi. Khám mắt định kỳ mỗi 6 tháng là món quà sáng suốt nhất cha mẹ dành cho con.",
      attribution: "ThS. BS. Võ Thảo Vy — Chuyên khoa Nhãn nhi"
    },
    sections: [
      {
        id: "thoi-diem-kham-mat-tre",
        heading: "1. Khi nào nên đưa trẻ đi khám tầm soát mắt lần đầu?",
        paragraphs: [
          "Ngay cả khi trẻ không có biểu hiện bất thường, phụ huynh nên cho trẻ khám mắt định kỳ lúc 3 tuổi, trước khi vào lớp 1 và mỗi 6 tháng trong suốt bậc phổ thông.",
          "Với trẻ sinh non hoặc gia đình có cha mẹ cận/loạn thị nặng, lịch kiểm tra cần bắt đầu sớm hơn theo chỉ định bác sĩ nhãn nhi."
        ]
      },
      {
        id: "dieu-tri-nhuoc-thi",
        heading: "2. Chỉnh kính đúng độ và tập phục hồi nhược thị",
        paragraphs: [
          "Đo khúc xạ liệt điều tiết giúp loại trừ cận thị giả do co quắp điều tiết, tránh cắt kính quá độ gây nhức mỏi mắt.",
          "Phác đồ bịt mắt luân phiên kết hợp bài tập kích thích thị giác được cá thể hóa và theo dõi tiến triển thị lực từng tháng."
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
  { id: "services", label: "Khám mắt & Chẩn đoán", icon: "stethoscope" },
  { id: "portal", label: "Sổ khám bệnh điện tử", icon: "book-heart" },
  { id: "records", label: "Hồ sơ thị lực & Kính", icon: "file-text" },
  { id: "safety", label: "Bảo mật & Quy định", icon: "shield" }
];

export const defaultFaqEntries: readonly FaqEntry[] = [
  {
    id: "faq-1",
    categoryId: "booking",
    question: "Tôi cần đặt lịch khám mắt trước bao lâu và có cần đăng nhập tài khoản không?",
    answer:
      "Bạn có thể đặt lịch khám mắt trực tuyến bất cứ lúc nào chỉ trong 60 giây mà KHÔNG cần tạo tài khoản hay đặt cọc. Hệ thống xác nhận mã lịch hẹn ngay lập tức."
  },
  {
    id: "faq-2",
    categoryId: "booking",
    question: "Nếu bận đột xuất, tôi có thể đổi giờ hoặc hủy lịch hẹn trực tuyến không?",
    answer:
      "Có. Bạn chỉ cần mở Sổ khám bệnh, vào mục Lịch hẹn và chọn 'Đổi lịch' hoặc 'Hủy lịch' trước giờ hẹn tối thiểu 2 giờ, hoặc gọi hotline 1900 8668 để được hỗ trợ ngay."
  },
  {
    id: "faq-3",
    categoryId: "pricing",
    question: "Phòng khám có áp dụng BHYT và bảo lãnh viện phí bảo hiểm tư nhân không?",
    answer:
      "Phòng Khám Chuyên Khoa Mắt Ánh Sáng hỗ trợ thanh toán BHYT theo quy định hiện hành và liên kết bảo lãnh trực tiếp với hơn 20 hãng bảo hiểm sức khỏe tư nhân (Bảo Việt, PVI, Liberty, Manulife...)."
  },
  {
    id: "faq-4",
    categoryId: "pricing",
    question: "Bảng giá niêm yết đã bao gồm chụp OCT hoặc đo bản đồ giác mạc chưa?",
    answer:
      "Chi phí khám mắt chuyên khoa và từng kỹ thuật cận lâm sàng (chụp OCT võng mạc, đo nhãn áp, đo bản đồ giác mạc, siêu âm mắt) đều được niêm yết công khai. Bác sĩ luôn tư vấn rõ chi phí trước khi chỉ định."
  },
  {
    id: "faq-5",
    categoryId: "services",
    question: "Khi đi khám đáy mắt hoặc đo khúc xạ chuyên sâu tôi cần lưu ý gì?",
    answer:
      "Nếu có chỉ định nhỏ thuốc giãn đồng tử để soi đáy mắt hoặc liệt điều tiết, mắt có thể nhìn mờ gần và hơi chói sáng trong 3–6 giờ. Bạn nên mang theo kính râm và có người đi cùng hoặc hạn chế tự lái xe ngay sau khám."
  },
  {
    id: "faq-6",
    categoryId: "services",
    question: "Bao lâu thì có kết quả chụp OCT võng mạc, đo thị trường và đơn kính?",
    answer:
      "Các kỹ thuật chẩn đoán hình ảnh nhãn khoa như đo khúc xạ, đo nhãn áp, chụp OCT võng mạc và đo bản đồ giác mạc có kết quả ngay trong buổi khám (15–30 phút) và đồng bộ trực tiếp lên Sổ khám bệnh điện tử."
  },
  {
    id: "faq-7",
    categoryId: "portal",
    question: "Sổ khám bệnh điện tử dùng để làm gì và kích hoạt như thế nào?",
    answer:
      "Sổ khám bệnh giúp bạn theo dõi biểu đồ độ cận/loạn, kết quả chụp OCT, chỉ số nhãn áp, đơn thuốc nhỏ mắt và lịch tái khám. Chọn 'Sổ khám bệnh', nhấn 'Đăng ký' và nhập mã OTP 6 chữ số để kích hoạt."
  },
  {
    id: "faq-8",
    categoryId: "portal",
    question: "Tôi có thể nhắn tin hỏi bác sĩ nhãn khoa sau phẫu thuật hoặc khi đeo kính Ortho-K không?",
    answer:
      "Có. Trong mục Tin nhắn của Sổ khám bệnh, bạn có thể gửi câu hỏi theo dõi sau mổ Phaco, cách vệ sinh kính Ortho-K hoặc phản hồi triệu chứng trực tiếp tới bác sĩ điều trị."
  },
  {
    id: "faq-9",
    categoryId: "records",
    question: "Tôi có thể xem lại đơn kính và lịch sử độ cận của con qua từng lần khám ở đâu?",
    answer:
      "Toàn bộ lịch sử khám mắt, thông số đơn kính (cầu, trụ, trục, khoảng cách đồng tử PD) và ảnh chụp OCT đều được lưu trữ có hệ thống trong Sổ khám bệnh điện tử."
  },
  {
    id: "faq-10",
    categoryId: "safety",
    question: "Thông tin bệnh án nhãn khoa của tôi được bảo mật như thế nào?",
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
    year: "2016",
    title: "Thành lập Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    description: "Khởi đầu tại Quận 3, TP. Hồ Chí Minh với định hướng chăm sóc nhãn khoa chuyên sâu và chuẩn hóa quy trình đo khúc xạ."
  },
  {
    year: "2018",
    title: "Đầu tư hệ thống chụp OCT & bản đồ giác mạc 3D",
    description: "Trang bị máy chụp cắt lớp võng mạc OCT, sinh hiển vi đèn khe kỹ thuật số và máy đo nhãn áp không tiếp xúc."
  },
  {
    year: "2020",
    title: "Ra mắt Trung tâm Kiểm soát Cận thị Học đường & Ortho-K",
    description: "Triển khai phác đồ kiểm soát cận thị cá thể hóa bằng kính Ortho-K và đo chiều dài trục nhãn cầu cho trẻ em."
  },
  {
    year: "2022",
    title: "Mở rộng Đơn vị Phẫu thuật Phaco & Tầm soát Võng mạc",
    description: "Ứng dụng vi phẫu Phaco không khâu điều trị đục thủy tinh thể và tầm soát chuyên sâu Glaucoma – võng mạc đái tháo đường."
  },
  {
    year: "2024",
    title: "Đạt mốc 150.000+ lượt khám nhãn khoa an toàn",
    description: "Liên kết bảo lãnh viện phí với hơn 20 đối tác bảo hiểm và đạt tỷ lệ hài lòng 4.9/5 từ người bệnh."
  },
  {
    year: "2026",
    title: "Nền tảng phòng khám mắt số toàn diện",
    description: "Kết nối liền mạch từ đặt lịch khám mắt 60 giây trên thucphamthuytrang.site đến Sổ khám bệnh nhãn khoa điện tử thời gian thực."
  }
];

export const defaultAboutValues = [
  { code: "01", title: "Chính xác nhãn khoa", detail: "Mọi chẩn đoán khúc xạ, võng mạc và chỉ định phẫu thuật dựa trên bằng chứng lâm sàng chuẩn quốc tế." },
  { code: "02", title: "Tận tâm lắng nghe", detail: "Dành đủ thời gian giải thích rõ từng chỉ số thị lực, nhãn áp và hình ảnh OCT cho người bệnh." },
  { code: "03", title: "Minh bạch chi phí", detail: "Công khai bảng giá khám mắt, cận lâm sàng, kính Ortho-K và quyền lợi bảo hiểm trước khi thực hiện." },
  { code: "04", title: "An toàn dữ liệu", detail: "Bảo vệ tuyệt đối quyền riêng tư và hồ sơ thị lực cá nhân theo Nghị định 13/2023/NĐ-CP." },
  { code: "05", title: "Cải tiến liên tục", detail: "Ứng dụng quy trình tiếp đón số giúp giảm thời gian chờ xuống dưới 10 phút." }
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
    name: "Gói Khám Mắt Cơ Bản",
    description: "Phù hợp kiểm tra thị lực định kỳ, đo khúc xạ và tầm soát bệnh lý bề mặt nhãn cầu.",
    monthlyPriceVnd: 250000,
    annualPriceVnd: 200000,
    ctaLabel: "Chọn Gói Cơ Bản",
    features: [
      "Khám lâm sàng trực tiếp với Bác sĩ Chuyên khoa Mắt",
      "Đo thị lực, đo khúc xạ tự động & kê đơn kính chuẩn",
      "Soi bán phần trước bằng sinh hiển vi đèn khe",
      "Đo nhãn áp không tiếp xúc & lưu Sổ khám bệnh điện tử"
    ]
  },
  {
    id: "standard",
    name: "Gói Tầm Soát Toàn Diện & OCT",
    badge: "PHỔ BIẾN NHẤT",
    description: "Tầm soát chuyên sâu đáy mắt, võng mạc đái tháo đường, Glaucoma và khô mắt văn phòng.",
    monthlyPriceVnd: 750000,
    annualPriceVnd: 620000,
    highlighted: true,
    ctaLabel: "Đặt Gói Toàn Diện",
    features: [
      "Tất cả quyền lợi của Gói Khám Mắt Cơ Bản",
      "Chụp cắt lớp võng mạc OCT hoàng điểm & gai thị (RNFL)",
      "Chụp ảnh màu đáy mắt & kiểm tra tuyến Meibomius khô mắt",
      "Tư vấn 1-1 đọc ảnh OCT và phác đồ bảo vệ thị lực cá nhân",
      "Ưu tiên khung giờ khám không chờ đợi"
    ]
  },
  {
    id: "premium",
    name: "Gói Chuyên Sâu Phaco / Ortho-K",
    description: "Đánh giá tiền phẫu đục thủy tinh thể hoặc thiết kế phác đồ kiểm soát cận thị học đường.",
    monthlyPriceVnd: 1650000,
    annualPriceVnd: 1390000,
    ctaLabel: "Chọn Gói Chuyên Sâu",
    features: [
      "Tất cả quyền lợi của Gói Tầm Soát Toàn Diện & OCT",
      "Đo bản đồ giác mạc 3D & đo sinh trắc học trục nhãn cầu",
      "Đếm tế bào nội mô giác mạc & tư vấn kính nội nhãn / Ortho-K",
      "Nhắn tin theo dõi trực tiếp với bác sĩ chuyên khoa trong 30 ngày",
      "Hồ sơ theo dõi thị lực dài hạn cho cả gia đình"
    ]
  }
];

export const defaultPricingComparisonRows = [
  {
    feature: "Khám lâm sàng Bác sĩ Chuyên khoa Mắt",
    starter: "1 lượt",
    standard: "1 lượt + tái khám",
    premium: "Theo dõi sát 30 ngày"
  },
  {
    feature: "Đo khúc xạ, sinh hiển vi & đo nhãn áp",
    starter: "Đầy đủ tiêu chuẩn",
    standard: "Đầy đủ + đánh giá khô mắt",
    premium: "Chuyên sâu + liệt điều tiết"
  },
  {
    feature: "Chẩn đoán hình ảnh nhãn khoa (OCT / Bản đồ giác mạc)",
    starter: "Chỉ định theo nhu cầu",
    standard: "Chụp OCT + Ảnh đáy mắt",
    premium: "OCT + Bản đồ 3D + Sinh trắc học"
  },
  {
    feature: "Theo dõi bác sĩ qua Sổ khám bệnh điện tử",
    starter: "Xem đơn kính & kết quả",
    standard: "Tư vấn đọc ảnh OCT",
    premium: "Nhắn tin trực tiếp 30 ngày"
  },
  {
    feature: "Ưu tiên tiếp đón & bảo lãnh BHYT/BH tư",
    starter: "Tiêu chuẩn",
    standard: "Ưu tiên khung giờ",
    premium: "Phòng chờ riêng & điều phối 1-1"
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
        : "Tầm soát thị lực";
    const slug = sec.content.slug || sec.sectionKey;
    const doctorName = sec.content.doctorName || staff[0]?.fullName || "BS. CKII Nguyễn Minh Quang";
    parsedFromCms.push({
      slug,
      category,
      title: sec.content.title,
      excerpt: sec.content.excerpt,
      publishedAt: sec.content.publishedAt || "18/05/2026",
      readTime: sec.content.readTime || "5 phút đọc",
      doctorName,
      doctorTitle: sec.content.doctorTitle || "Bác sĩ Chuyên khoa Mắt",
      doctorInitials: doctorName.split(/\s+/).slice(-2).map((p) => p[0] ?? "").join("").toUpperCase() || "BS",
      featured: sec.content.featured === "true",
      coverMetrics: [
        { value: sec.content.metric1Value || "98%", label: sec.content.metric1Label || "Độ hài lòng" },
        { value: sec.content.metric2Value || "30 phút", label: sec.content.metric2Label || "Thời gian tầm soát" },
        { value: sec.content.metric3Value || "24/7", label: sec.content.metric3Label || "Theo dõi online" }
      ],
      keyTakeaways: [
        sec.content.takeaway1 || sec.content.excerpt,
        sec.content.takeaway2 || "Đặt lịch khám mắt định kỳ mỗi 6 tháng để theo dõi thị lực và sức khỏe đáy mắt."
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
      ? "Phòng Khám Chuyên Khoa Mắt Ánh Sáng"
      : rawTitle;
  const rawAddress = settings?.contactInfo.address?.trim() || "";
  const address =
    !rawAddress || rawAddress.toLowerCase().includes("123 clinic street")
      ? "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
      : rawAddress;

  return {
    brandName,
    logoUrl: settings?.logoUrl ?? null,
    phone: settings?.contactInfo.phone || "1900 8668",
    email: settings?.contactInfo.email || "lienhe@thucphamthuytrang.site",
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
    case "Khúc xạ & Ortho-K":
    case "Tim mạch":
      return "cardiology";
    case "Phẫu thuật Phaco":
    case "Nội tiết":
      return "endocrine";
    case "Khô mắt & Giác mạc":
    case "Dinh dưỡng":
      return "nutrition";
    case "Nhãn nhi":
    case "Mẹ & Bé":
      return "maternity";
    case "Võng mạc & Glaucoma":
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
  if (lower.includes("phaco") || lower.includes("tim") || lower.includes("san") || lower.includes("me")) return "rose";
  if (lower.includes("nhan nhi") || lower.includes("nhi") || lower.includes("dinh duong")) return "emerald";
  if (lower.includes("kho mat") || lower.includes("giac mac") || lower.includes("da lieu") || lower.includes("noi tiet")) return "amber";
  if (lower.includes("vong mac") || lower.includes("glaucoma") || lower.includes("rang") || lower.includes("tam ly")) return "violet";
  if (lower.includes("khuc xa") || lower.includes("ortho") || lower.includes("hinh anh") || lower.includes("sieu am")) return "sky";
  return "teal";
}

export function canonicalizeVietnameseSpecialty(raw: string | null | undefined): string {
  const trimmed = (raw ?? "").trim();
  if (!trimmed) return "Chuyên khoa Mắt";

  const key = trimmed
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/gi, "d")
    .toLowerCase()
    .replace(/\s+/g, " ");

  if (key.includes("ortho") || key.includes("khuc xa") || key.includes("can thi")) {
    return "Khúc xạ & Ortho-K";
  }
  if (key.includes("phaco") || key.includes("duc thuy tinh the")) {
    return "Phẫu thuật Phaco";
  }
  if (key.includes("vong mac") || key.includes("glaucoma") || key.includes("day mat") || key.includes("oct")) {
    return "Võng mạc & Glaucoma";
  }
  if (key.includes("kho mat") || key.includes("giac mac")) {
    return "Khô mắt & Giác mạc";
  }
  if (key.includes("nhan nhi") || key.includes("nhuoc thi")) {
    return "Nhãn nhi";
  }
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
  if (key.includes("nhan khoa") || key.includes("chuyen khoa mat") || key === "mat" || key === "ophthalmology") {
    return "Chuyên khoa Mắt";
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
    return "Khám mắt tổng quát";
  }
  if (key.includes("chuyen khoa sau") || key === "specialist" || key === "other" || key === "chuyen khoa") {
    return "Chuyên khoa Mắt sâu";
  }

  return trimmed;
}
