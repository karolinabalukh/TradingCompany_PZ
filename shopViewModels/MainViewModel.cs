using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using shopBL;
using shopDTO;
using System.Collections.ObjectModel;
using System;

namespace shopViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IProductService _productService;
        private readonly IUserSession _userSession;

        [ObservableProperty]
        private string _welcomeMessage = "Каталог товарів";

        public ObservableCollection<ProductDTO> Products { get; } = new ObservableCollection<ProductDTO>();

        public bool IsLoggedIn => _userSession.IsLoggedIn;
        public bool IsGuest => !_userSession.IsLoggedIn;
        public string ActiveUserName => _userSession.IsLoggedIn ? $"Привіт, {_userSession.CurrentUser!.FirstName}!" : "";

        public MainViewModel(IProductService productService, IUserSession userSession)
        {
            _productService = productService;
            _userSession = userSession;
            LoadProducts();
        }

        [RelayCommand]
        private void LoadProducts()
        {
            Products.Clear();
            foreach (var product in _productService.GetAllProducts())
            {
                Products.Add(product);
            }
        }


        public Action OnOpenLogin { get; set; } = null!;

        [RelayCommand]
        private void OpenLogin()
        {
            OnOpenLogin?.Invoke();
            RefreshHeader();
        }


        [RelayCommand]
        private void Logout()
        {
            _userSession.Logout();
            RefreshHeader();
        }


        private void RefreshHeader()
        {
            OnPropertyChanged(nameof(IsLoggedIn));
            OnPropertyChanged(nameof(IsGuest));
            OnPropertyChanged(nameof(ActiveUserName));
        }
    }
}