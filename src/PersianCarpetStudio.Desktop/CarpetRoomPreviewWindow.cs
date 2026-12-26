using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Interactive 3D room preview showing a physically scaled carpet placement.</summary>
public sealed class CarpetRoomPreviewWindow : Window
{
    private readonly PerspectiveCamera _camera;
    private readonly CarpetRoomSceneResult _layout;
    private double _yaw = 38;
    private double _pitch = 28;
    private double _zoom = 1;

    public CarpetRoomPreviewWindow(
        CarpetDocument document,
        IReadOnlyDictionary<int, CarpetSurfaceProfile> profiles,
        CarpetRoomSceneOptions? options = null,
        double appliedPressureKPa = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(profiles);
        _layout = CarpetRoomSceneSimulator.Simulate(document, options);
        var surface = CarpetSurfaceSimulator.Simulate(
            document, profiles, appliedPressureKPa: appliedPressureKPa);
        Title = $"نمایش فرش در اتاق — {document.Name}";
        Width = 1180;
        Height = 820;
        MinWidth = 760;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(14, 21, 31));

        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(115, 115, 115)));
        scene.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-0.4, -0.5, -1)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(105, 105, 105), new Vector3D(0.7, 0.3, -0.4)));

        AddRoom(scene, _layout);
        AddCarpet(scene, document, surface, _layout, profiles);

        var viewport = new Viewport3D { ClipToBounds = true, Camera = _camera = new PerspectiveCamera
        {
            FieldOfView = 42,
            NearPlaneDistance = 0.01,
            FarPlaneDistance = 250
        }};
        viewport.Children.Add(new ModelVisual3D { Content = scene });
        UpdateCamera();

        var info = new TextBlock
        {
            Text = $"اتاق {_layout.RoomWidthMeters:0.##} × {_layout.RoomLengthMeters:0.##} متر  |  فرش {_layout.CarpetWidthMeters:0.###} × {_layout.CarpetLengthMeters:0.###} متر  |  چرخش {_layout.CarpetRotationDegrees:0.#}°  |  پوشش کف {_layout.FloorCoveragePercent:0.##}%  |  ارتفاع سطح {surface.MinimumHeightMillimeters:0.#}–{surface.MaximumHeightMillimeters:0.#} mm",
            Foreground = new SolidColorBrush(Color.FromRgb(244, 208, 145)),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(14),
            FontSize = 13
        };
        var controls = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(8) };
        controls.Children.Add(CreateButton("چرخش چپ", () => { _yaw -= 12; UpdateCamera(); }));
        controls.Children.Add(CreateButton("چرخش راست", () => { _yaw += 12; UpdateCamera(); }));
        controls.Children.Add(CreateButton("نمای بالاتر", () => { _pitch = Math.Clamp(_pitch + 6, 12, 72); UpdateCamera(); }));
        controls.Children.Add(CreateButton("نمای پایین‌تر", () => { _pitch = Math.Clamp(_pitch - 6, 12, 72); UpdateCamera(); }));
        controls.Children.Add(CreateButton("بزرگ‌نمایی +", () => { _zoom = Math.Clamp(_zoom * 1.12, 0.55, 2.5); UpdateCamera(); }));
        controls.Children.Add(CreateButton("بزرگ‌نمایی −", () => { _zoom = Math.Clamp(_zoom / 1.12, 0.55, 2.5); UpdateCamera(); }));
        controls.Children.Add(CreateButton("بازنشانی", () => { _yaw = 38; _pitch = 28; _zoom = 1; UpdateCamera(); }));

        var root = new DockPanel();
        DockPanel.SetDock(info, Dock.Top);
        DockPanel.SetDock(controls, Dock.Bottom);
        root.Children.Add(info);
        root.Children.Add(controls);
        root.Children.Add(viewport);
        Content = root;
    }

    private static void AddRoom(Model3DGroup scene, CarpetRoomSceneResult room)
    {
        scene.Children.Add(CreateQuad(
            new Point3D(0, 0, 0), new Point3D(room.RoomWidthMeters, 0, 0),
            new Point3D(room.RoomWidthMeters, room.RoomLengthMeters, 0),
            new Point3D(0, room.RoomLengthMeters, 0),
            Color.FromRgb(116, 105, 91), 0.18));

        var wallHeight = room.WallHeightMeters;
        var back = CreateQuad(
            new Point3D(0, room.RoomLengthMeters, 0),
            new Point3D(room.RoomWidthMeters, room.RoomLengthMeters, 0),
            new Point3D(room.RoomWidthMeters, room.RoomLengthMeters, wallHeight),
            new Point3D(0, room.RoomLengthMeters, wallHeight),
            Color.FromRgb(192, 184, 169), 0.08);
        var left = CreateQuad(
            new Point3D(0, 0, 0), new Point3D(0, room.RoomLengthMeters, 0),
            new Point3D(0, room.RoomLengthMeters, wallHeight), new Point3D(0, 0, wallHeight),
            Color.FromRgb(161, 169, 174), 0.05);
        scene.Children.Add(back);
        scene.Children.Add(left);
    }

    private static GeometryModel3D CreateQuad(
        Point3D a, Point3D b, Point3D c, Point3D d, Color color, double specular)
    {
        var mesh = new MeshGeometry3D();
        mesh.Positions.Add(a); mesh.Positions.Add(b); mesh.Positions.Add(c); mesh.Positions.Add(d);
        mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(1); mesh.TriangleIndices.Add(2);
        mesh.TriangleIndices.Add(0); mesh.TriangleIndices.Add(2); mesh.TriangleIndices.Add(3);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var material = new MaterialGroup();
        material.Children.Add(new DiffuseMaterial(brush));
        material.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(225, 225, 225)), specular));
        return new GeometryModel3D(mesh, material) { BackMaterial = material };
    }

    private static void AddCarpet(
        Model3DGroup scene,
        CarpetDocument document,
        CarpetSurfaceSimulationResult surface,
        CarpetRoomSceneResult room,
        IReadOnlyDictionary<int, CarpetSurfaceProfile> profiles)
    {
        var grid = document.Grid;
        var meshes = new Dictionary<int, MeshGeometry3D>();
        var step = Math.Max(1, (int)Math.Ceiling(Math.Max(grid.Width, grid.Height) / 180d));
        var radians = room.CarpetRotationDegrees * Math.PI / 180d;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        var cellX = 0.07 / document.Density.Horizontal;
        var cellY = 0.07 / document.Density.Vertical;

        for (var y = 0; y < grid.Height; y += step)
        for (var x = 0; x < grid.Width; x += step)
        {
            var paletteIndex = grid.GetColorIndex(x, y);
            if (!meshes.TryGetValue(paletteIndex, out var mesh))
                meshes.Add(paletteIndex, mesh = new MeshGeometry3D());

            var width = Math.Min(step, grid.Width - x) * cellX;
            var height = Math.Min(step, grid.Height - y) * cellY;
            var localX0 = x * cellX - room.CarpetWidthMeters / 2;
            var localX1 = localX0 + width;
            var localY0 = y * cellY - room.CarpetLengthMeters / 2;
            var localY1 = localY0 + height;
            var yarnProfile = profiles[paletteIndex];
            var pileDirection = yarnProfile.PileDirectionDegrees * Math.PI / 180d;
            var directionalCoordinate = x * Math.Cos(pileDirection) + y * Math.Sin(pileDirection);
            var yarnGrainRelief = Math.Sin(directionalCoordinate * Math.PI * 2) *
                                  yarnProfile.YarnDiameterMillimeters * 0.04;
            var z = (room.CarpetThicknessMillimeters + surface.GetHeight(x, y) + yarnGrainRelief) / 1000d;
            var points = new[]
            {
                Transform(localX0, localY0, z), Transform(localX1, localY0, z),
                Transform(localX1, localY1, z), Transform(localX0, localY1, z)
            };
            var first = mesh.Positions.Count;
            foreach (var point in points) mesh.Positions.Add(point);
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 2); mesh.TriangleIndices.Add(first + 1);
            mesh.TriangleIndices.Add(first); mesh.TriangleIndices.Add(first + 3); mesh.TriangleIndices.Add(first + 2);
        }

        foreach (var (paletteIndex, mesh) in meshes)
        {
            var color = document.Palette[paletteIndex];
            var brush = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue));
            brush.Freeze();
            var material = new MaterialGroup();
            material.Children.Add(new DiffuseMaterial(brush));
            var profile = profiles[paletteIndex];
            var fiberSheen = profile.Material switch
            {
                CarpetYarnMaterialKind.Silk => 1.25,
                CarpetYarnMaterialKind.Synthetic => 1.1,
                CarpetYarnMaterialKind.Cotton => 0.7,
                CarpetYarnMaterialKind.Wool => 0.75,
                _ => 0.9
            };
            var sheen = Math.Clamp(profile.Sheen * fiberSheen, 0, 1);
            var diameterAdjustment = Math.Clamp((0.3 - profile.YarnDiameterMillimeters) * 8, -2, 2);
            var specularAlpha = (byte)Math.Round(sheen * 180);
            var specularPower = 2 + (1 - profile.Roughness) * 38 + diameterAdjustment;
            material.Children.Add(new SpecularMaterial(
                new SolidColorBrush(Color.FromArgb(specularAlpha, 255, 255, 255)), specularPower));
            scene.Children.Add(new GeometryModel3D(mesh, material) { BackMaterial = material });
        }

        Point3D Transform(double x, double y, double z)
        {
            var rotatedX = x * cos - y * sin + room.CarpetCenterXMeters;
            var rotatedY = x * sin + y * cos + room.CarpetCenterYMeters;
            return new Point3D(rotatedX, rotatedY, z);
        }
    }

    private static Button CreateButton(string label, Action action)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(4),
            MinWidth = 92
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void UpdateCamera()
    {
        var centerX = _layout.RoomWidthMeters / 2;
        var centerY = _layout.RoomLengthMeters / 2;
        var extent = Math.Max(_layout.RoomWidthMeters, _layout.RoomLengthMeters);
        var yaw = _yaw * Math.PI / 180d;
        var pitch = _pitch * Math.PI / 180d;
        var radius = extent * 1.75 / _zoom;
        var horizontal = radius * Math.Cos(pitch);
        _camera.Position = new Point3D(
            centerX + horizontal * Math.Sin(yaw),
            centerY - horizontal * Math.Cos(yaw),
            radius * Math.Sin(pitch));
        _camera.LookDirection = new Vector3D(
            centerX - _camera.Position.X,
            centerY - _camera.Position.Y,
            0.5 - _camera.Position.Z);
        _camera.UpDirection = new Vector3D(0, 0, 1);
    }
}
