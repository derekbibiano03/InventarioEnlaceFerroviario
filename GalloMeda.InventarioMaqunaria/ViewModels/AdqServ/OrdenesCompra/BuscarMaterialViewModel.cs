using Inventario.Core.DTOs.Materiales;
using Inventario.Core.Services.Catalogos;
using Inventario.Data.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Linq;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace Inventario.Desktop.ViewModels
{
    public class BuscarMaterialViewModel : INotifyPropertyChanged
    {
        private string? _filtroTexto;
        private MaterialesDto? _materialSeleccionado;
        private readonly DispatcherTimer _debounceTimer;

        private readonly InventarioContext _context;
        private readonly CatalogoGruposService _grupoService;
        private readonly CatalogoMateriales _catalogoMaterialesService;

        private ObservableCollection<MaterialesDto> _materialesSource = new();
        public ICollectionView MaterialesFiltrados { get; }

        public ObservableCollection<CatalogoGrupo> Grupos { get; } = new();
        public ObservableCollection<CatalogoClasificacione> Clasificaciones { get; } = new();
        public ObservableCollection<CatalogoSubclasificacione> SubClasificaciones { get; } = new();
        public ObservableCollection<string> UnidadesMedida { get; } = new() { "PZA", "LT", "MT", "KG", "SERV" };

        private string _descripcionCortaNew = string.Empty;
        public string DescripcionCortaNew
        {
            get => _descripcionCortaNew;
            set { _descripcionCortaNew = value; OnPropertyChanged(); }
        }

        private string _descripcionLargaNew = string.Empty;
        public string DescripcionLargaNew
        {
            get => _descripcionLargaNew;
            set { _descripcionLargaNew = value; OnPropertyChanged(); }
        }

        private string _noParteNew = string.Empty;
        public string NoParteNew
        {
            get => _noParteNew;
            set { _noParteNew = value; OnPropertyChanged(); }
        }

        // Ajusta el tipo a int? si IdGrupo, IdClasificacion e IdSubclasificacion son enteros en el modelo
        private string? _grupoNew;
        public string? GrupoNew
        {
            get => _grupoNew;
            set { _grupoNew = value; OnPropertyChanged(); }
        }

        private string? _clasificacionNew;
        public string? ClasificacionNew
        {
            get => _clasificacionNew;
            set { _clasificacionNew = value; OnPropertyChanged(); }
        }

        private string? _subclasificacionNew;
        public string? SubclasificacionNew
        {
            get => _subclasificacionNew;
            set { _subclasificacionNew = value; OnPropertyChanged(); }
        }

        private string _unidadMedidaNew = string.Empty;
        public string UnidadMedidaNew
        {
            get => _unidadMedidaNew;
            set { _unidadMedidaNew = value; OnPropertyChanged(); }
        }

        private string _detallesNew = string.Empty;
        public string DetallesNew
        {
            get => _detallesNew;
            set { _detallesNew = value; OnPropertyChanged(); }
        }

        public string? FiltroTexto
        {
            get => _filtroTexto;
            set
            {
                if (_filtroTexto != value)
                {
                    _filtroTexto = value;
                    OnPropertyChanged();
                    _debounceTimer.Stop();
                    _debounceTimer.Start();
                }
            }
        }

        public MaterialesDto? MaterialSeleccionado
        {
            get => _materialSeleccionado;
            set
            {
                _materialSeleccionado = value;
                OnPropertyChanged();
            }
        }

        // 1. Agrega este evento en BuscarMaterialViewModel
        public event Action? MaterialCreadoYSeleccionado;

        public ICommand RegistrarMaterialCommand { get; }

        public BuscarMaterialViewModel(IEnumerable<MaterialesDto> catalogoMateriales)
        {
            _context = new InventarioContext();
            _grupoService = new CatalogoGruposService(_context);
            _catalogoMaterialesService = new CatalogoMateriales(_context);

            RegistrarMaterialCommand = new RelayCommand(EjecutarRegistrarMaterial);

            _materialesSource = new ObservableCollection<MaterialesDto>(catalogoMateriales);
            MaterialesFiltrados = CollectionViewSource.GetDefaultView(_materialesSource);
            MaterialesFiltrados.Filter = FiltrarMaterial;

            _debounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _debounceTimer.Tick += (_, _) =>
            {
                _debounceTimer.Stop();
                MaterialesFiltrados.Refresh();
            };

            CargarDatosIniciales();
        }

        public void CargarDatosIniciales()
        {
            try
            {
                Grupos.Clear();
                foreach (var grupo in _grupoService.ObtenerGrupos())
                {
                    Grupos.Add(grupo);
                }

                SubClasificaciones.Clear();
                foreach (var subClas in _catalogoMaterialesService.ObtenerSubClasificaciones())
                {
                    SubClasificaciones.Add(subClas);
                }

                Clasificaciones.Clear();
                foreach (var clas in _catalogoMaterialesService.ObtenerClasificaciones())
                {
                    Clasificaciones.Add(clas);
                }
            }
            catch (Exception ex)
            {
                string mensajeError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                MessageBox.Show(mensajeError, "Error al Cargar Catálogos", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EjecutarRegistrarMaterial()
        {
            if (string.IsNullOrWhiteSpace(GrupoNew))
                throw new Exception("El campo 'Grupo' es obligatorio.");
            try
            {
                if (string.IsNullOrWhiteSpace(DescripcionCortaNew))
                    throw new Exception("El campo 'Descripcion Corta' es obligatorio.");

                if (string.IsNullOrWhiteSpace(DescripcionLargaNew))
                    throw new Exception("El campo 'Descripcion Larga' es obligatorio.");

                string noParte = NoParteNew.Trim();
                string descCorta = DescripcionCortaNew.Trim();
                string descLarga = DescripcionLargaNew.Trim();
                string unidad = UnidadMedidaNew.Trim();

                var entidadCreada = _catalogoMaterialesService.CrearMaterial(
                    descCorta,
                    descLarga,
                    noParte,
                    (GrupoNew ?? string.Empty).Trim(),
                    (ClasificacionNew ?? string.Empty).Trim(),
                    (SubclasificacionNew ?? string.Empty).Trim(),
                    unidad,
                    DetallesNew.Trim());

                if (entidadCreada != null)
                {
                    var materialDto = _catalogoMaterialesService.ObtenerMaterialPorId(entidadCreada.IdMaterial)
                        ?? new MaterialesDto
                        {
                            IdMaterial = entidadCreada.IdMaterial,
                            NoParte = entidadCreada.NoParte ?? string.Empty,
                            DescripcionCorta = entidadCreada.DescripcionCorta ?? string.Empty,
                            DescripcionLarga = entidadCreada.DescripcionLarga ?? string.Empty,
                            UnidadMedida = entidadCreada.UnidadMedida ?? string.Empty,
                            Detalles = entidadCreada.Detalles ?? string.Empty
                        };

                    _filtroTexto = string.Empty;
                    OnPropertyChanged(nameof(FiltroTexto));

                    _materialesSource.Add(materialDto);
                    MaterialesFiltrados.Refresh();
                    MaterialSeleccionado = materialDto;

                    MessageBox.Show("¡Material registrado exitosamente!", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                    MaterialCreadoYSeleccionado?.Invoke();
                }
            }
            catch (Exception ex)
            {
                string mensajeError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                MessageBox.Show(mensajeError, "Error al Registrar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void RecargarDatos()
        {
            try
            {
                CargarDatosIniciales();

                // Verifica que ObtenerMaterialInfoOC() devuelva IEnumerable<MaterialesDto>
                var materialesActualizados = _catalogoMaterialesService.ObtenerMaterialInfoOC();

                _materialesSource.Clear();
                foreach (var item in materialesActualizados)
                {
                    _materialesSource.Add(item);
                }

                MaterialesFiltrados.Refresh();
            }
            catch (Exception ex)
            {
                string mensajeError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                MessageBox.Show(mensajeError, "Error al Recargar Datos", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool FiltrarMaterial(object obj)
        {
            if (string.IsNullOrWhiteSpace(FiltroTexto))
                return true;

            if (obj is MaterialesDto mat)
            {
                return (!string.IsNullOrEmpty(mat.NoParte) && mat.NoParte.Contains(FiltroTexto, StringComparison.OrdinalIgnoreCase)) ||
                       (!string.IsNullOrEmpty(mat.DescripcionCorta) && mat.DescripcionCorta.Contains(FiltroTexto, StringComparison.OrdinalIgnoreCase)) ||
                       (!string.IsNullOrEmpty(mat.Clasificacion) && mat.Clasificacion.Contains(FiltroTexto, StringComparison.OrdinalIgnoreCase)) ||
                       (!string.IsNullOrEmpty(mat.Subclasificacion) && mat.Subclasificacion.Contains(FiltroTexto, StringComparison.OrdinalIgnoreCase));
            }
            return false;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}