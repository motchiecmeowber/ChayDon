// Regular customers and their lines per question, copied from GDD chapter 5 (tables "Khách quen" and "Câu dẫn và
// phản hồi của khách quen"). Used by RunSceneSetup to fill the street assets.
public static class StreetLines
{
    public static readonly (string street, string customer)[] Customers =
    {
        ("Nguyễn Huệ", "Cậu Phát"),
        ("Lê Lợi", "Anh Tuấn"),
        ("Đồng Khởi", "Dì Mai"),
        ("Lý Tự Trọng", "Bác Hai"),
        ("Hai Bà Trưng", "Bà Năm"),
        ("Pasteur", "Chị Hạnh"),
        ("Lê Duẩn", "Cô Lan"),
        ("Hàm Nghi", "Chú Dũng"),
        ("Tôn Đức Thắng", "Anh Khải"),
        ("Trần Hưng Đạo", "Ông Sáu"),
        ("Phạm Ngũ Lão", "Chị Vy"),
        ("Thái Văn Lung", "Anh Hải"),
    };

    // question code -> lead-in before the question, praise after a right answer
    public static readonly (string code, string lead, string praise)[] Leads =
    {
        ("1a", "Con biết không, chỗ này xưa chẳng phải đường đâu. Nó từng là gì?", "Đúng, một con kênh! Để tui kể."),
        ("1b", "Giờ phố đi bộ đông vui vậy, mà con đoán nó hoàn thành năm nào?", "Đúng, năm 2015! Tui kể thêm cho."),
        ("2a", "Đố con: vị vua mang tên con đường này nổi tiếng với cuộc khởi nghĩa nào?", "Chuẩn, khởi nghĩa Lam Sơn! Nghe anh kể thêm về con đường nè."),
        ("2b", "Hồi xưa đại lộ này mang tên một thống đốc người Pháp đó. Con đoán tên gì?", "Chuẩn, Bonard! Anh kể thêm cho nghe."),
        ("3a", "Ngày trước người Sài Gòn gọi con đường này là đường gì, con biết không?", "Đúng, đường Tự Do. Dì kể thêm tên cũ nữa nha."),
        ("3b", "Khách nước ngoài hay hỏi dì tên con đường này nghĩa là gì. Còn con, Đồng Khởi nhắc tới điều gì?", "Đúng, một phong trào nổi dậy. Dì kể thêm nha."),
        ("4a", "Người được đặt tên cho con đường này hy sinh khi còn rất trẻ. Con đoán lúc đó anh ấy bao nhiêu tuổi?", "Đúng, mới 17 tuổi. Bác kể thêm cho con nghe."),
        ("4b", "Tòa nhà cổ ở đây ngày xưa là dinh Gia Long. Con biết nay nó là bảo tàng nào không?", "Đúng rồi. Bác kể thêm nhé."),
        ("5a", "Con đường này mang tên hai chị em đánh giặc từ xưa. Con nhớ hai bà tên gì không?", "Giỏi, Trưng Trắc và Trưng Nhị. Bà kể tiếp nghe."),
        ("5b", "Hồi đó hai bà đứng lên chống lại triều đại nào phương Bắc, con nhớ không?", "Giỏi, nhà Hán! Bà kể thêm nghe."),
        ("6a", "Mà con có biết viện nghiên cứu ở đầu đường này được lập lần đầu từ năm nào không?", "Đúng rồi, năm 1891! Chị kể thêm nha."),
        ("6b", "Ông Pasteur, người được đặt tên cho đường này, là nhà khoa học nước nào nhỉ?", "Đúng, nước Pháp! Chị kể thêm nha."),
        ("7a", "Đại lộ này mang tên một người từng giữ chức vụ rất lớn của Đảng. Con đoán xem là chức gì?", "Đúng rồi, Tổng Bí thư! Để cô kể thêm."),
        ("7b", "Ông Lê Duẩn sinh ra ở tỉnh nào, con còn nhớ bài học không?", "Đúng, Quảng Trị. Cô kể thêm nhé."),
        ("8a", "Người mang tên con đường này bị đày đi rất xa. Con biết ông bị đày đi đâu không?", "Đúng, Algeria. Chú kể thêm."),
        ("8b", "Trong những năm lưu đày ấy, ông theo đuổi một nghề nghệ thuật. Con đoán là nghề gì?", "Đúng, họa sĩ! Chú kể thêm."),
        ("9a", "Ông Tôn Đức Thắng từng giữ chức vụ nào, con còn nhớ không?", "Đúng, Chủ tịch nước. Anh kể thêm nhé."),
        ("9b", "Hồi trẻ ông học nghề và làm thợ gần đầu con đường này. Chỗ đó là nơi nào?", "Chuẩn, xưởng Ba Son. Anh kể thêm nhé."),
        ("10a", "Hồi xưa đại lộ này mang tên một vị tướng Pháp đó. Con đoán tên gì?", "Đúng, Galliéni! Ông kể thêm nghe."),
        ("10b", "Người được đặt tên cho con đường này nổi tiếng vì ba lần đánh bại giặc nào, con còn nhớ không?", "Đúng, quân Mông Cổ! Ông kể thêm nghe."),
        ("11a", "Phạm Ngũ Lão là tướng đời nào ha, con biết không?", "Chuẩn, đời Trần! Chị kể thêm nha."),
        ("11b", "Khách ba lô ở đây đông lắm. Con đoán khu phố này giờ nổi tiếng là khu gì?", "Đúng, khu du lịch ba lô! Chị kể thêm nha."),
        ("12a", "Ông Thái Văn Lung làm nghề gì hồi trước, con đoán thử?", "Đúng, luật sư! Anh kể thêm nhé."),
        ("12b", "Con đường này từng mang tên Pasteur từ năm 1897. Trước đó nó tên gì?", "Đúng, phố Bệnh viện. Anh kể thêm nhé."),
    };
}
