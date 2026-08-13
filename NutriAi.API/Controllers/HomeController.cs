using Microsoft.AspNetCore.Mvc;
using NutriAIBackend; 

namespace NutriAI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // taraıcı api/ nutrition olarak çağıracak
    public class NutritionController : ControllerBase
    {
        // 1. sol menü makale listesi
        [HttpGet("menu")]
        public IActionResult GetMenuStructure()
        {
            var nutriAI = new NutriAssistantConfig { AssistantName = "NutriAI" };


            var colyakGroup = new DiseaseGroupCategory { Title = "Çölyak Hastalığı Bilgi Tabanı" };
            colyakGroup.Articles.Add(new MedicalArticle { Title = "Glutensiz Tahıllar ve Çapraz Bulaşma", SourceFile = "colyak_tahil_makale.pdf" });

            var diyabetGroup = new DiseaseGroupCategory { Title = "Diyabet (Şeker) Bilgi Tabanı" };
            diyabetGroup.Articles.Add(new MedicalArticle { Title = "Glisemik İndeks Kılavuzu", SourceFile = "diyabet_glisemik_index.pdf" });

            nutriAI.Categories.Add(colyakGroup);
            nutriAI.Categories.Add(diyabetGroup);

            // html i pasladık
            return Ok(nutriAI);
        }

        // 2.kullanıcıya cevap veren method
        [HttpPost("ask")]
        public IActionResult AskQuestion([FromBody] UserQuery query)
        {


            string AIAnswer = "";
            string AISource = "";

            if (query.Question.Contains("çölyak") || query.Question.Contains("gluten"))
            {
                AIAnswer = "Yüklenen makaleye göre karabuğday glutensizdir ancak çapraz bulaşmaya dikkat edilmelidir.";
                AISource = "Kaynak: colyak_tahil_makale.pdf";
            }
            else
            {
                AIAnswer = "Yüklediğiniz makalelerde bu gıdaya dair bir kısıtlama bulunamadı.";
                AISource = "Genel Sağlık Rehberi";
            }

            return Ok(new { answer = AIAnswer, source = AISource });
        }
    }

    public class UserQuery
    {
        public string Question { get; set; }
    }
}