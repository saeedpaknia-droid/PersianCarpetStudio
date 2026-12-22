using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>A lightweight WPF 3D relief preview of the knot map.</summary>
public sealed class Carpet3DPreviewWindow : Window
{
    public Carpet3DPreviewWindow(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Title = $"3D carpet preview — {document.Name}";
        Width = 1050;
        Height = 760;
        MinWidth = 640;
        MinHeight = 480;
        Background = new SolidColorBrush(Color.FromRgb(20, 24, 32));

        var viewport = new Viewport3D { ClipToBounds = true };
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(95, 95, 95)));
        scene.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-0.4, -0.6, -1)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(100, 100, 100), new Vector3D(0.7, 0.4, -0.5)));

        var grid = document.Grid;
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
            var z = 0.012 + brightness * 0.012;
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
            material.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), 18));
            var model = new GeometryModel3D(pair.Value, material) { BackMaterial = material };
            scene.Children.Add(model);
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

        var extent = Math.Max(grid.Width, grid.Height) / (double)scale;
        var camera = new PerspectiveCamera
        {
            Position = new Point3D(0, -extent * 1.15, extent * 0.95),
            LookDirection = new Vector3D(0, extent * 1.15, -extent * 0.95),
            UpDirection = new Vector3D(0, 0, 1),
            FieldOfView = 42,
            NearPlaneDistance = 0.001,
            FarPlaneDistance = 100
        };
        viewport.Camera = camera;
        viewport.Children.Add(new ModelVisual3D { Content = scene });

        var info = new TextBlock
        {
            Text = $"3D relief preview  •  {grid.Width:N0} × {grid.Height:N0} knots  •  preview sampling: every {step} knot(s)",
            Foreground = Brushes.White,
            Margin = new Thickness(14),
            FontSize = 13
        };
        var layout = new DockPanel();
        DockPanel.SetDock(info, Dock.Top);
        layout.Children.Add(info);
        layout.Children.Add(viewport);
        Content = layout;
    }
}
