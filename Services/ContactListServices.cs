using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DbAdoEf.Data;
using DbAdoEf.Models;
using Microsoft.EntityFrameworkCore;

namespace DbAdoEf.Services;

public class ContactListService
{
    public async Task<List<ContactRowDto>> GetContactsAsync(string? search, string? sortBy, CancellationToken token)
    {
        await using var db = new AppDbContext();
        IQueryable<Contact> query = db.Contacts;

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.FullName.Contains(search) ||
                                    (c.Email != null && c.Email.Contains(search)) ||
                                    (c.Phone != null && c.Phone.Contains(search)));
        }

        query = sortBy switch
        {
            "Name" => query.OrderBy(c => c.FullName),
            "Email" => query.OrderBy(c => c.Email),
            _ => query.OrderBy(c => c.Id)
        };

        return await query.Select(c => new ContactRowDto
        {
            Id = c.Id,
            FullName = c.FullName,
            Email = c.Email,
            Phone = c.Phone,
            DepartmentName = c.DepartmentName,
            IsActive = c.IsActive
        }).ToListAsync(token);
    }
}