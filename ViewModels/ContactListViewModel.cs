using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DbAdoEf.Models;
using DbAdoEf.Services;

namespace DbAdoEf.ViewModels;

public partial class ContactsListViewModel : ObservableObject
{
    private readonly ContactListService _service = new();
    private CancellationTokenSource? _cts;

    public ObservableCollection<ContactRowDto> Contacts { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedSort = "Name";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private string _errorText = string.Empty;
    [ObservableProperty] private ContactRowDto? _selectedContact;

    [ObservableProperty] private int _activeCount;

    public ContactsListViewModel()
    {
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        IsBusy = true;
        ErrorText = string.Empty;

        try
        {
            var data = await _service.GetContactsAsync(SearchText, SelectedSort, token);

            Contacts.Clear();
            foreach (var contact in data)
            {
                Contacts.Add(contact);
            }

            ActiveCount = Contacts.Count(c => c.IsActive);
            StatusText = $"Всего: {Contacts.Count} | Активных: {ActiveCount}";
        }
        catch (OperationCanceledException)
        {
            StatusText = "Загрузка была отменена пользователем.";
        }
        catch (Exception ex)
        {
            ErrorText = $"Не удалось загрузить данные: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CancelLoad()
    {
        _cts?.Cancel();
    }

    [RelayCommand]
    private void ClearFilter()
    {
        SearchText = string.Empty;
        SelectedSort = "Name";
        _ = LoadAsync();
    }
}