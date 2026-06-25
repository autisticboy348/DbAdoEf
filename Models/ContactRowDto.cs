namespace DbAdoEf.Models;

public class ContactRowDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsActive { get; set; }
}