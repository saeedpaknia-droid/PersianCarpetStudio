using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>A lightweight WPF 3D relief preview with interactive orbit and zoom controls.</summary>
public sealed class Carpet3DPreviewWindow : Window
{
    private readonly PerspectiveCamera _camera;
    private double _yaw;
    private double _pitch = 38;
    private double _distance = 1.5;
    private readonly double _extent;

    public Carpet3DPreviewWindow(
        CarpetDocument document,
        IReadOnlyDictionary<int, CarpetSurfaceProfile>? surfaceProfiles = null,
        double appliedPressureKPa = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        Title = $"3D carpet preview — {document.Name}";
        Width = 1050;
        Height = 760;
        MinWidth = 640;
        MinHeight = 480;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var viewport = new Viewport3D { ClipToBounds = true };
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(95, 95, 95)));
        scene.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-0.4, -0.6, -1)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(100, 100, 100), new Vector3D(0.7, 0.4, -0.5)));

        var grid = document.Grid;
        var surface = surfaceProfiles is null ? null : CarpetSurfaceSimulator.Simulate(
            document, surfaceProfiles, appliedPressureKPa: appliedPressureKPa);
        var step = Math.Max(1, (int)Math.Ceiling(Math.Max(grid.Width, grid.Height) / 160d));
        var scale = Math.Max(grid.Width, grid.Height);
        var meshes = new Dictionary<int, MeshGeometry3D>();

        for (var y = 0; y < grid.Height; y += step)
        for (var x = 0; x < grid.Width; x += step)
        {
            var paletteIndex = grid.GetColorIndex(x, y);
            if (!meshes.TryGetValue(paletteIndex, out var mesh))
            {
                mesh = new MeshGeometry3D();
                meshes.Add(paletteIndex, mesh);
            }

            var cellWidth = Math.Min(step, grid.Width - x);
            var cellHeight = Math.Min(step, grid.Height - y);
            var x0 = (x - grid.Width / 2d) / scale;
            var x1 = (x + cellWidth - grid.Width / 2d) / scale;
            var y0 = (grid.Height / 2d - y) / scale;
            var y1 = (grid.Height / 2d - y - cellHeight) / scale;
            var color = document.Palette[paletteIndex];
            var brightness = (color.Red + color.Green + color.Blue) / (3d * 255d);
            var physicalHeight = surface?.GetHeight(x, y) ?? 6.0;
            var profileForKnot = surfaceProfiles is not null && surfaceProfiles.TryGetValue(paletteIndex, out var knotProfile)
                ? knotProfile
                : null;
            var pileDirection = (profileForKnot?.PileDirectionDegrees ?? 0) * Math.PI / 180d;
            var yarnDiameter = profileForKnot?.YarnDiameterMillimeters ?? 0.25;
            var directionalCoordinate = x * Math.Cos(pileDirection) + y * Math.Sin(pileDirection);
            var yarnGrainRelief = Math.Sin(directionalCoordinate * Math.PI * 2) * yarnDiameter * 0.04;
            var z = 0.012 + brightness * 0.004 + (physicalHeight + yarnGrainRelief) * 0.0015;
            var first = mesh.Positions.Count;
            mesh.Positions.Add(new Point3D(x0, y0, z));
            mesh.Positions.Add(new Point3D(x1, y0, z));
            mesh.Positions.Add(new Point3D(x1, y1, z));
            mesh.Positions.Add(new Point3D(x0, y1, z));
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 2); mesh.TriangleIndices.Add(first + 1);
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 3); mesh.TriangleIndices.Add(first + 2);
        }

        foreach (var pair in meshes)
        {
            var color = document.Palette[pair.Key];
            var brush = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue));
            brush.Freeze();
            var material = new MaterialGroup();
            material.Children.Add(new DiffuseMaterial(brush));
            var profile = surfaceProfiles is not null && surfaceProfiles.TryGetValue(pair.Key, out var found)
                ? found
                : null;
            var fiberSheen = profile?.Material switch
            {
                CarpetYarnMaterialKind.Silk => 1.25,
                CarpetYarnMaterialKind.Synthetic => 1.1,
                CarpetYarnMaterialKind.Cotton => 0.7,
                CarpetYarnMaterialKind.Wool => 0.75,
                _ => 0.9
            };
            var sheen = Math.Clamp((profile?.Sheen ?? 0.15) * fiberSheen, 0, 1);
            var roughness = profile?.Roughness ?? 0.72;
            var diameterAdjustment = Math.Clamp((0.3 - (profile?.YarnDiameterMillimeters ?? 0.25)) * 8, -2, 2);
            var specularAlpha = (byte)Math.Round(sheen * 180);
            var specularPower = 2 + (1 - roughness) * 38 + diameterAdjustment;
            material.Children.Add(new SpecularMaterial(
                new SolidColorBrush(Color.FromArgb(specularAlpha, 255, 255, 255)), specularPower));
            scene.Children.Add(new GeometryModel3D(pair.Value, material) { BackMaterial = material });
        }

        var backing = new MeshGeometry3D();
        var halfWidth = grid.Width / (2d * scale) + 0.012;
        var halfHeight = grid.Height / (2d * scale) + 0.012;
        backing.Positions.Add(new Point3D(-halfWidth, halfHeight, -0.012));
        backing.Positions.Add(new Point3D(halfWidth, halfHeight, -0.012));
        backing.Positions.Add(new Point3D(halfWidth, -halfHeight, -0.012));
        backing.Positions.Add(new Point3D(-halfWidth, -halfHeight, -0.012));
        backing.TriangleIndices.Add(0); backing.TriangleIndices.Add(1); backing.TriangleIndices.Add(2);
        backing.TriangleIndices.Add(0); backing.TriangleIndices.Add(2); backing.TriangleIndices.Add(3);
        var backingMaterial = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(38, 29, 22)));
        scene.Children.Add(new GeometryModel3D(backing, backingMaterial) { BackMaterial = backingMaterial });

        _extent = Math.Max(grid.Width, grid.Height) / (double)scale;
        _camera = new PerspectiveCamera { FieldOfView = 42, NearPlaneDistance = 0.001, FarPlaneDistance = 100 };
        UpdateCamera();
        viewport.Camera = _camera;
        viewport.Children.Add(new ModelVisual3D { Content = scene });

        var info = new TextBlock
        {
            Text = surface is null
                ? $"3D relief preview  •  {grid.Width:N0} × {grid.Height:N0} knots  •  preview sampling: every {step} knot(s)"
                : $"3D pile/loop relief  •  {grid.Width:N0} × {grid.Height:N0} knots  •  height: {surface.MinimumHeightMillimeters:0.##}–{surface.MaximumHeightMillimeters:0.##} mm  •  sampling: every {step} knot(s)",
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(14),
            FontSize = 13
        };
        var controls = new WrapPanel
        {
            Margin = new Thickness(10, 4, 10, 10),
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(13, 32, 56))
        };
        controls.Children.Add(CreateButton("Rotate left", (_, _) => ChangeYaw(-15)));
        controls.Children.Add(CreateButton("Rotate right", (_, _) => ChangeYaw(15)));
        controls.Children.Add(CreateButton("Tilt up", (_, _) => ChangePitch(8)));
        controls.Children.Add(CreateButton("Tilt down", (_, _) => ChangePitch(-8)));
        controls.Children.Add(CreateButton("Zoom −", (_, _) => ChangeZoom(1.15)));
        controls.Children.Add(CreateButton("Zoom +", (_, _) => ChangeZoom(1 / 1.15)));
        controls.Children.Add(CreateButton("Reset view", (_, _) => ResetCamera()));

        var layout = new DockPanel();
        DockPanel.SetDock(info, Dock.Top);
        DockPanel.SetDock(controls, Dock.Bottom);
        layout.Children.Add(info);
        layout.Children.Add(controls);
        layout.Children.Add(viewport);
        Content = layout;
    }

    private static Button CreateButton(string label, RoutedEventHandler onClick)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(4, 2, 4, 2),
            MinWidth = 86
        };
        button.Click += onClick;
        return button;
    }

    private void ChangeYaw(double amount)
    {
        _yaw = (_yaw + amount) % 360;
        UpdateCamera();
    }

    private void ChangePitch(double amount)
    {
        _pitch = Math.Clamp(_pitch + amount, 8, 78);
        UpdateCamera();
    }

    private void ChangeZoom(double factor)
    {
        _distance = Math.Clamp(_distance * factor, 0.75, 4.5);
        UpdateCamera();
    }

    private void ResetCamera()
    {
        _yaw = 0;
        _pitch = 38;
        _distance = 1.5;
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        var yaw = _yaw * Math.PI / 180d;
        var pitch = _pitch * Math.PI / 180d;
        var radius = _extent * _distance;
        var horizontal = radius * Math.Cos(pitch);
        var position = new Point3D(horizontal * Math.Sin(yaw), -horizontal * Math.Cos(yaw), radius * Math.Sin(pitch));
        _camera.Position = position;
        _camera.LookDirection = new Vector3D(-position.X, -position.Y, -position.Z);
        _camera.UpDirection = new Vector3D(0, 0, 1);
    }
}
