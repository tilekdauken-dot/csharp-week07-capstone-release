using Campus.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Campus.Web.Data;

public static class DemoStudents
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.Students.AnyAsync()) return;
        string[] first = ["Айдана","Арман","Аружан","Мирас","Әсел","Данияр","Айша","Ермек","Іңкәр","Аян","Меруерт","Жанат","Әлия","Саян","Айгерім"];
        string[] last = ["Еркінова","Саматов","Аманова","Ардақов","Қанатова","Әмірбек","Бекова","Серіков","Жомартова","Алмасов","Қайратова","Сұңқаров","Нұрланова","Асылов","Дәулетова"];
        for (var i = 0; i < first.Length; i++)
            db.Students.Add(new Student { FirstName = first[i], LastName = last[i],
                Specialty = i < 8 ? "Информатика" : i < 12 ? "Математика" : "Физика" });
        await db.SaveChangesAsync();
    }
}