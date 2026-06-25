using DbAdoEf.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;

namespace DbAdoEf.Data;

public class AppDbContext : DbContext
{
    public DbSet<Contact> Contacts { get; set; } = null!;

    public AppDbContext()
    {
        Database.EnsureCreated();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder
            .UseSqlite("Data Source=contacts.db")
            .LogTo(Console.WriteLine, LogLevel.Information);
    }
}