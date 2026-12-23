using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Creates a lightweight, non-editable 3D thumbnail for the main workspace.</summary>
internal static class CarpetMini3DPreview
{
    public static Viewport3D Create(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        const int maxSide = 72;
        var grid = document.Grid;
        var step = Math.Max(1, (int)Math.Ceiling(Math.Max(grid.Width, grid.Height) / (double)maxSide));
        var scale = Math.Max(grid.Width, grid.Height);
        var meshes = new Dictionary<int, MeshGeometry3D>();

        for (var y = 0; y < grid.Height; y += step)
        for (var x = 0; x < grid.Width; x += step)
        {
            var index = grid.GetColorIndex(x, y);
            if (!meshes.TryGetValue(index, out var mesh))
                meshes[index] = mesh = new MeshGeometry3D();

            var w = Math.Min(step, grid.Width - x);
            var h = Math.Min(step, grid.Height - y);
            var x0 = (x - grid.Width / 2d) / scale;
            var x1 = (x + w - grid.Width / 2d) / scale;
            var y0 = (grid.Height / 2d - y) / scale;
            var y1 = (grid.Height / 2d - y - h) / scale;
            var color = document.Palette[index];
            var z = 0.006 + ((color.Red + color.Green + color.Blue) / (3d * 255d)) * 0.009;
            var first = mesh.Positions.Count;
            mesh.Positions.Add(new Point3D(x0, y0, z));
            mesh.Positions.Add(new Point3D(x1, y0, z));
            mesh.Positions.Add(new Point3D(x1, y1, z));
            mesh.Positions.Add(new Point3D(x0, y1, z));
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 2); mesh.TriangleIndices.Add(first + 1);
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 3); mesh.TriangleIndices.Add(first + 2);
        }

        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(115, 115, 115)));
        scene.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-0.4, -0.6, -1)));
        foreach (var pair in meshes)
        {
            var c = document.Palette[pair.Key];
            var brush = new SolidColorBrush(Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue));
            brush.Freeze();
            var material = new DiffuseMaterial(brush);
            scene.Children.Add(new GeometryModel3D(pair.Value, material) { BackMaterial = material });
        }

        var halfW = grid.Width / (2d * scale) + 0.01;
        var halfH = grid.Height / (2d * scale) + 0.01;
        var baseMesh = new MeshGeometry3D();
        baseMesh.Positions.Add(new Point3D(-halfW, halfH, -0.012));
        baseMesh.Positions.Add(new Point3D(halfW, halfH, -0.012));
        baseMesh.Positions.Add(new Point3D(halfW, -halfH, -0.012));
        baseMesh.Positions.Add(new Point3D(-halfW, -halfH, -0.012));
        baseMesh.TriangleIndices.Add(0); baseMesh.TriangleIndices.Add(1); baseMesh.TriangleIndices.Add(2);
        baseMesh.TriangleIndices.Add(0); baseMesh.TriangleIndices.Add(2); baseMesh.TriangleIndices.Add(3);
        var baseMaterial = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(47, 34, 24)));
        scene.Children.Add(new GeometryModel3D(baseMesh, baseMaterial) { BackMaterial = baseMaterial });

        var extent = Math.Max(grid.Width, grid.Height) / (double)scale;
        var camera = new PerspectiveCamera
        {
            Position = new Point3D(extent * 0.72, -extent * 1.05, extent * 0.92),
            LookDirection = new Vector3D(-extent * 0.72, extent * 1.05, -extent * 0.92),
            UpDirection = new Vector3D(0, 0, 1),
            FieldOfView = 42,
            NearPlaneDistance = 0.001,
            FarPlaneDistance = 20
        };
        var viewport = new Viewport3D { Camera = camera, ClipToBounds = true, MinHeight = 120 };
        viewport.Children.Add(new ModelVisual3D { Content = scene });
        return viewport;
    }
}
