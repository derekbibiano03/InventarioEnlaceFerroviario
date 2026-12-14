using Inventario.Desktop.ViewModels.CatalogosViewModel;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Inventario.Desktop.Views.UserControllers.Catalogos
{
    /// <summary>
    /// Lógica de interacción para CatalogoProveedoresView.xaml
    /// </summary>
    public partial class CatalogoProveedoresView : UserControl
    {
        public CatalogoProveedoresView()
        {
            InitializeComponent();
            this.DataContext = new ProveedoresViewModel();
        }
    }
}
