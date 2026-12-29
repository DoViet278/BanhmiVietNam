using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BanhMi.EditorTools
{
    /// <summary>Writes the default story texts.</summary>
    public static class PrototypeStoryBuilder
    {
        public static void Fill(StoryData story, CustomerData mentor, CustomerData firstCustomer)
        {
            DialogueLine[] Mentor(params string[] texts) => texts
                .Select((text, i) => new DialogueLine { speaker = mentor, text = text, happy = i == texts.Length - 1 }).ToArray();

            story.welcomeText = "Bạn luôn mơ có một quầy bánh mì của riêng mình. Hôm nay, một chiếc xe nhỏ ở góc phố đông vui " +
                "đã là của bạn. Chỉ có một vấn đề: bạn gần như chẳng có đồng nào!";
            story.afterWelcome = Mentor(
                "Chào con! Cô là Cô Ba, đã bán bánh mì ở góc phố này ba mươi năm rồi.",
                "Lúc mới bắt đầu, đồng nào cũng quý. Chỉ mua những gì bán được, và đừng bao giờ phí bánh ngon nha con!");
            story.capitalText = "Bạn đã dành dụm được {money}. Mọi nguyên liệu đều mua bằng số tiền này, nên hãy tiêu thật khéo.";

            story.shopIntro = Mentor(
                "Đây là cửa hàng nguyên liệu. Giá tính theo từng phần, và con thấy được mình đang có bao nhiêu.",
                "Làm bánh thì phải có bánh mì. Nhấn dấu + để cho một ổ vào giỏ nha con.");
            story.shopList = Mentor(
                "Giỏi lắm! Còn phải có nhân nữa. Nhấn Mua đủ hôm nay để thêm mọi thứ khách hôm nay sẽ gọi.");
            story.shopBuy = Mentor(
                "Xem kỹ tổng tiền trước khi trả nha. Tiền tiêu ở đây phải bán được bánh mới lấy lại được!");
            story.shopDone = Mentor("Đủ nguyên liệu rồi. Mở quầy thôi con!");

            story.firstCustomer = new[]
            {
                new DialogueLine { speaker = firstCustomer, text = "Chào chủ quán! Đây là quầy bánh mì mới phải không ạ? Cho em một ổ truyền thống nha!", happy = true },
                new DialogueLine { speaker = mentor, text = "Khách đầu tiên của con kìa! Kéo bánh mì vào lò, rồi lấy ra khi kim chỉ vào vùng xanh.", happy = true }
            };
            story.spreading = Mentor("Giòn rụm luôn! Giờ kéo dao qua bơ rồi phết lên bánh. Làm y vậy với pate nha con.");
            story.placing = Mentor("Đẹp lắm. Giờ kéo nhân lên bánh. Dòng chữ dưới khay gỗ cho con biết còn thiếu gì.");
            story.cutting = Mentor("Dưa leo phải cắt lát trước. Kéo vào thớt rồi vuốt dao theo đường nét đứt.");
            story.serving = Mentor("Nhìn ngon quá! Nhấn Giao bánh để đưa cho khách nha con.");

            story.firstSale = Mentor(
                "Ổ bánh đầu tiên bán được rồi! {money} vào thẳng túi con đó.",
                "Tiền nguyên liệu con đã trả ở cửa hàng, nên bây giờ không bị trừ thêm nữa.");
            story.restocking = Mentor(
                "Dùng tiền kiếm được để mua thêm nguyên liệu. Nút cửa hàng có số màu đỏ là có món sắp hết đó.",
                "Hết ngày con sẽ thấy mình lãi bao nhiêu. Chúc may mắn nha, chủ quán!");
            story.rescue = Mentor(
                "Trời ơi, hết nguyên liệu mà cũng hết tiền rồi hả? Hồi xưa cô cũng từng bị vậy một lần.",
                "Cầm {money} này làm lại đi con. Chỉ một lần này thôi nha! Mua đúng những gì khách gọi thôi.");
            EditorUtility.SetDirty(story);
        }
    }
}
