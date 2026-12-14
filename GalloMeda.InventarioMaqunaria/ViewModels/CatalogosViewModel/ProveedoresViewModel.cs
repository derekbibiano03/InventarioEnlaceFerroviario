using DocumentFormat.OpenXml.Office2013.Excel;
using Inventario.Core.Services.Catalogos;
using Inventario.Data.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Input;

namespace Inventario.Desktop.ViewModels.CatalogosViewModel
{
    public class ProveedoresViewModel
    {
        public readonly CatalogoProveedoresService _proveedoresService;

        public ObservableCollection<CatalogoProveedore> Proveedores { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private string _razonSocial = string.Empty;
        public string RazonSocial
        {
            get => _razonSocial;
            set { _razonSocial = value; OnPropertyChanged(); }
        }


        private string _numeroT = string.Empty;
        public string NumeroT
        {
            get => _numeroT;
            set { _numeroT = value; OnPropertyChanged(); }
        }

        private string _correoE = string.Empty;
        public string CorreoE
        {
            get => _correoE;
            set { _correoE = value; OnPropertyChanged(); }
        }

        private string _calle = string.Empty;
        public string Calle
        {
            get => _calle;
            set { _calle = value; OnPropertyChanged(); }
        }

        private string _numero = string.Empty;
        public string Numero
        {
            get => _numero;
            set { _numero = value; OnPropertyChanged(); }
        }

        private string _colonia = string.Empty;
        public string Colonia
        {
            get => _colonia;
            set { _colonia = value; OnPropertyChanged(); }
        }

        private string _codigoP = string.Empty;
        public string CodigoP
        {
            get => _codigoP;
            set { _codigoP = value; OnPropertyChanged(); }
        }

        private string _ciudad = string.Empty;
        public string Ciudad
        {
            get => _ciudad;
            set { _ciudad = value; OnPropertyChanged(); }
        }

        private string _estado = string.Empty;
        public string Estado
        {
            get => _estado;
            set { _estado = value; OnPropertyChanged(); }
        }

        private string _pais = string.Empty;
        public string Pais
        {
            get => _pais;
            set { _pais = value; OnPropertyChanged(); }
        }

        private string _rfc = string.Empty;
        public string Rfc
        {
            get => _rfc;
            set { _rfc = value; OnPropertyChanged(); }
        }

        private string _contacto = string.Empty;
        public string Contacto
        {
            get => _contacto;
            set { _contacto = value; OnPropertyChanged(); }
        }

        public ICommand RegistrarProveedorCommand { get; }

        public ProveedoresViewModel() 
        {
            var contexto = new InventarioContext();
            _proveedoresService = new CatalogoProveedoresService(contexto);
            Proveedores = new ObservableCollection<CatalogoProveedore>();
            RegistrarProveedorCommand = new RelayCommand(EjecutarRegistrarProveedores);

            CargarProveedores();
        }

        public void CargarProveedores() 
        {
            Proveedores.Clear();
            var datos = _proveedoresService.ObtenerProveedores();
            foreach (var dato in datos) 
            {
                Proveedores.Add(dato);
            }
        }

        private void EjecutarRegistrarProveedores()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(RazonSocial))
                {
                    throw new Exception("El campo 'Razon Social' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Rfc))
                {
                    throw new Exception("El campo 'RFC' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(NumeroT))
                {
                    throw new Exception("El campo 'Numero Telefonico' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(CorreoE))
                {
                    throw new Exception("El campo 'Correo Electronico' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Calle))
                {
                    throw new Exception("El campo 'Calle' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Numero))
                {
                    throw new Exception("El campo 'Numero Direccion' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Ciudad))
                {
                    throw new Exception("El campo 'Ciudad' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Estado))
                {
                    throw new Exception("El campo 'Estado' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Pais))
                {
                    throw new Exception("El campo 'Pais' es obligatorio.");
                }

                if (string.IsNullOrWhiteSpace(Contacto))
                {
                    throw new Exception("El campo 'Contacto' es obligatorio.");
                }

                var nuevoProveedor = new CatalogoProveedore
                {
                    RazonSocial = RazonSocial.Trim(),
                    NumeroTelefonico = NumeroT.Trim(),
                    CorreoElectronico = CorreoE.Trim(),
                    Calle = Calle.Trim(),
                    Numero = Numero.Trim(),
                    Colonia = Colonia?.Trim() ?? string.Empty,
                    CodigoP = CodigoP?.Trim() ?? string.Empty,
                    Ciudad = Ciudad.Trim(),
                    Estado = Estado.Trim(),
                    Pais = Pais.Trim(),
                    Rfc = Rfc.Trim().ToUpperInvariant(),
                    Contacto = Contacto.Trim()
                };

                bool guardarRegistro = _proveedoresService.RegistrarProveedor(nuevoProveedor);

                if (guardarRegistro)
                {
                    MessageBox.Show("¡Material registrado exitosamente!", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                string mensajeError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                MessageBox.Show(mensajeError, "Error al Registrar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}
