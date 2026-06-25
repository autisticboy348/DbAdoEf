using System;
using System.Linq;
using System.Threading.Tasks;
using DbAdoEf.Data;
using DbAdoEf.Models;
using Microsoft.EntityFrameworkCore;

namespace DbAdoEf;

class Program
{
    static async Task Main(string[] args)
    {
        using var db = new AppDbContext();
        await db.Database.MigrateAsync();

        Console.WriteLine("--- Выполнение сценариев проверки ---");

        await RunScenarioA();
        await RunScenarioB();
        await RunScenarioC();
        await RunScenarioD();
        await RunScenarioE();
    }

    static async Task<bool> TrySaveChangesAsync(AppDbContext context)
    {
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Console.WriteLine($"[КОНФЛИКТ КОНКУРЕНЦИИ]: Изменения не сохранены. Данные были изменены другим процессом. {ex.Message}");
            return false;
        }
        catch (DbUpdateException ex)
        {
            Console.WriteLine($"[ОГРАНИЧЕНИЕ БАЗЫ ДАННЫХ]: Нарушена уникальность или правила полей. {ex.InnerException?.Message ?? ex.Message}");
            return false;
        }
    }

    static async Task RunScenarioA()
    {
        Console.WriteLine("\n--- Сценарий A ---");
        using var db = new AppDbContext();

        var first = await db.Contacts.FirstOrDefaultAsync();
        if (first == null) return;

        var duplicate = new Contact
        {
            FullName = "Дубликат А",
            Email = first.Email,
            Phone = "UniquePhone123",
            IsActive = true
        };

        db.Contacts.Add(duplicate);
        await TrySaveChangesAsync(db);
    }

    static async Task RunScenarioB()
    {
        Console.WriteLine("\n--- Сценарий B ---");
        using var db = new AppDbContext();

        var contacts = await db.Contacts.Take(2).ToListAsync();
        if (contacts.Count < 2) return;

        contacts[1].Phone = contacts[0].Phone;
        contacts[1].Version = Guid.NewGuid().ToString();

        await TrySaveChangesAsync(db);
    }

    static async Task RunScenarioC()
    {
        Console.WriteLine("\n--- Сценарий C ---");
        using var db = new AppDbContext();
        bool filterValue = true;

        var result = await db.Contacts
            .FromSqlInterpolated($"SELECT * FROM Contacts WHERE IsActive = {filterValue} ORDER BY FullName")
            .AsNoTracking()
            .ToListAsync();

        Console.WriteLine($"Выведено активных контактов: {result.Count}");
    }

    static async Task RunScenarioD()
    {
        Console.WriteLine("\n--- Сценарий D ---");
        using var db = new AppDbContext();
        string targetEmail = "rawsql.demo@example.com";

        var exists = await db.Contacts.AnyAsync(c => c.Email == targetEmail);
        if (!exists)
        {
            db.Contacts.Add(new Contact { FullName = "RawSql Demo", Email = targetEmail, Phone = "555-000", IsActive = true });
            await db.SaveChangesAsync();
        }

        int affectedRows = await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE Contacts SET IsActive = false WHERE Email = {targetEmail}");

        Console.WriteLine($"Затронуто строк: {affectedRows}");

        var updatedContact = await db.Contacts.FirstOrDefaultAsync(c => c.Email == targetEmail);
        Console.WriteLine($"Результат проверки LINQ: IsActive = {updatedContact?.IsActive}");
    }

    static async Task RunScenarioE()
    {
        Console.WriteLine("\n--- Сценарий E ---");
        using var dbSetup = new AppDbContext();
        var target = await dbSetup.Contacts.FirstOrDefaultAsync();
        if (target == null) return;

        using var dbA = new AppDbContext();
        using var dbB = new AppDbContext();

        var contactA = await dbA.Contacts.FirstAsync(c => c.Id == target.Id);
        var contactB = await dbB.Contacts.FirstAsync(c => c.Id == target.Id);

        contactA.FullName = "Изменено Контекстом А";
        contactA.Version = Guid.NewGuid().ToString();
        await dbA.SaveChangesAsync();
        Console.WriteLine("Контекст А успешно сохранил изменения.");

        contactB.Phone = "777-777-77";
        contactB.Version = Guid.NewGuid().ToString();

        try
        {
            await dbB.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            Console.WriteLine("Контекст B поймал DbUpdateConcurrencyException, как и ожидалось.");

            await dbB.Entry(contactB).ReloadAsync();
            Console.WriteLine($"Актуальные данные из базы после Reload: FullName = '{contactB.FullName}', Phone = '{contactB.Phone}'");
        }
    }
}