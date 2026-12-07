using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
// Varianta A: scena de noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinarele: aprinde / stinge (pe rând)";
    private const string ToggleFlashlight = "lanterna: pornită / oprită";

    private const int LampCount = 4;
    private const float LampHeight = 2.85f;
    private const float LampDelay = 0.5f;
    private const float LampFade = 0.6f;
    private const float FlashlightFade = 0.3f;

    private static readonly Vector3[] LampPositions =
    {
        new(-4.5f, LampHeight, 3.5f), new(4.5f, LampHeight, 3.5f),
        new(4.5f, LampHeight, -4.5f), new(-4.5f, LampHeight, -4.5f),
    };

    private static readonly Vector3 MoonDir = new Vector3(0.5f, -0.35f, 0.8f).Normalized();
    private static readonly Vector3 MoonColor = new(0.55f, 0.65f, 1.0f);
    private static readonly Vector3 Ambient = new(0.06f, 0.07f, 0.12f);
    private static readonly Vector3 LampColor = new(1.0f, 0.78f, 0.45f);

    private Material _night = null!;

    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private readonly Tween[] _lampTweens = new Tween[LampCount];
    private readonly bool[] _lampStarted = new bool[LampCount];
    private readonly float[] _lampPower = new float[LampCount];
    private bool _lampsOn = true;
    private float _sequenceTime;

    private Tween _flashlight = null!;
    private bool _flashlightOn = true;

    private float _time;

    public override string Name => "noapte";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleFlashlight };

    public override string Status =>
        $"felinare: {(_lampsOn ? "aprinse" : "stinse")} | lanternă: {(_flashlightOn ? "pornită" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 4.5f, 17.0f);
        CameraTarget = new Vector3(0.0f, 2.0f, 0.0f);

        input.Bind(ToggleLamps, Keys.Space);
        input.Bind(ToggleFlashlight, Keys.T);

        _night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.0f, 0.35f)
            .Param("uSpotAngle", 8.0f, 40.0f, 18.0f)
            .Param("uKs", 0.0f, 1.5f, 0.35f)
            .Param("uShininess", 1.0f, 128.0f, 24.0f);

        Mesh cube = AddMesh(Shapes.Cube());
        Mesh cylinder = AddMesh(Shapes.Cylinder(0.5f, 1.0f, 32));
        Mesh sphere = AddMesh(Shapes.Sphere(1.0f, 32, 16));
        Mesh torus = AddMesh(Shapes.Torus(1.6f, 0.12f, 48, 16));
        Mesh floor = AddMesh(Shapes.Quad(40.0f, 40.0f));

        SceneObject ground = AddObject("podea", floor, _night);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);
        ground.Tint = new Color4(0.36f, 0.37f, 0.42f, 1.0f);

        var wall1 = new Color4(0.85f, 0.78f, 0.65f, 1.0f);
        var wall2 = new Color4(0.75f, 0.82f, 0.85f, 1.0f);
        var roof = new Color4(0.55f, 0.22f, 0.18f, 1.0f);
        BuildHouse(cube, new Vector3(-6.0f, 0, -8.0f), 0, 5.0f, 3.2f, 3.5f, wall1, roof);
        BuildHouse(cube, new Vector3(0.0f, 0, -8.5f), 0, 4.0f, 4.0f, 3.5f, wall2, roof);
        BuildHouse(cube, new Vector3(6.0f, 0, -8.0f), 0, 5.0f, 3.2f, 3.5f, wall1, roof);
        BuildHouse(cube, new Vector3(-9.0f, 0, 0.0f), 90, 5.0f, 3.6f, 3.5f, wall2, roof);
        BuildHouse(cube, new Vector3(9.0f, 0, 0.0f), -90, 5.0f, 3.6f, 3.5f, wall1, roof);

        var stone = new Color4(0.6f, 0.6f, 0.62f, 1.0f);
        Part("bazinul fântânii", cylinder, _night, null, new Vector3(0, 0.25f, 0), new Vector3(3.2f, 0.5f, 3.2f), stone);
        Part("marginea fântânii", torus, _night, null, new Vector3(0, 0.5f, 0), Vector3.One, stone);
        Part("apa", cylinder, _night, null, new Vector3(0, 0.52f, 0), new Vector3(3.0f, 0.04f, 3.0f),
             new Color4(0.15f, 0.3f, 0.45f, 1.0f));
        Part("coloana fântânii", cylinder, _night, null, new Vector3(0, 1.1f, 0), new Vector3(0.36f, 1.2f, 0.36f), stone);
        Part("globul fântânii", sphere, _night, null, new Vector3(0, 1.85f, 0), new Vector3(0.3f), stone);

        BuildBench(cube, new Vector3(-3.0f, 0, 2.4f), 30);
        BuildBench(cube, new Vector3(3.0f, 0, 2.4f), -30);
        BuildTree(cylinder, sphere, new Vector3(-7.0f, 0, 5.5f));
        BuildTree(cylinder, sphere, new Vector3(7.0f, 0, 5.5f));

        var pole = new Color4(0.18f, 0.2f, 0.22f, 1.0f);
        for (int i = 0; i < LampCount; i++)
        {
            Vector3 p = LampPositions[i];
            Part("stâlp", cylinder, _night, null, new Vector3(p.X, 1.5f, p.Z), new Vector3(0.14f, 3.0f, 0.14f), pole);
            Part("capul felinarului", cube, _night, null, new Vector3(p.X, 3.05f, p.Z), new Vector3(0.45f, 0.1f, 0.45f), pole);

            _bulbs[i] = Part("bec", sphere, null, null, p, new Vector3(0.16f), Color4.White);
            _bulbs[i].ShowNormals = false;

            _lampTweens[i] = Tween.Float(1.0f, 1.0f, LampFade, Easing.EaseInOut);
            _lampTweens[i].Update(LampFade);
            _lampStarted[i] = true;
            _lampPower[i] = 1.0f;
        }

        SceneObject moon = Part("luna", sphere, null, null, -MoonDir * 60.0f, new Vector3(3.0f),
                                new Color4(0.85f, 0.9f, 1.0f, 1.0f));
        moon.ShowNormals = false;

        _flashlight = Tween.Float(1.0f, 1.0f, FlashlightFade, Easing.EaseOut);
        _flashlight.Update(FlashlightFade);

        UpdateLightUniforms();
    }

    private void BuildHouse(Mesh cube, Vector3 position, float rotationY, float width, float height, float depth,
                            Color4 wall, Color4 roofColor)
    {
        SceneObject house = AddObject("casă", null);
        house.Transform.Position = position;
        house.Transform.Rotation = new Vector3(0, rotationY, 0);

        Part("pereți", cube, _night, house, new Vector3(0, height / 2, 0), new Vector3(width, height, depth), wall);

        float side = (depth + 0.4f) / MathF.Sqrt(2.0f);
        Part("acoperiș", cube, _night, house, new Vector3(0, height, 0), new Vector3(width + 0.4f, side, side),
             roofColor, new Vector3(45, 0, 0));

        float front = depth / 2 + 0.03f;
        Part("ușă", cube, _night, house, new Vector3(0, 0.75f, front), new Vector3(0.8f, 1.5f, 0.06f),
             new Color4(0.35f, 0.22f, 0.12f, 1.0f));
        foreach (float x in new[] { -width / 4, width / 4 })
        {
            Part("fereastră", cube, _night, house, new Vector3(x, height * 0.55f, front), new Vector3(0.7f, 0.9f, 0.06f),
                 new Color4(1.0f, 0.8f, 0.45f, 1.0f));
        }
    }

    private void BuildBench(Mesh cube, Vector3 position, float rotationY)
    {
        SceneObject bench = AddObject("bancă", null);
        bench.Transform.Position = position;
        bench.Transform.Rotation = new Vector3(0, rotationY, 0);

        var wood = new Color4(0.5f, 0.32f, 0.18f, 1.0f);
        var metal = new Color4(0.2f, 0.2f, 0.22f, 1.0f);
        Part("șezut", cube, _night, bench, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.1f, 0.5f), wood);
        Part("spătar", cube, _night, bench, new Vector3(0, 0.75f, -0.22f), new Vector3(1.8f, 0.45f, 0.06f), wood);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Part("picior", cube, _night, bench, new Vector3(x, 0.2f, 0), new Vector3(0.08f, 0.4f, 0.45f), metal);
        }
    }

    private void BuildTree(Mesh cylinder, Mesh sphere, Vector3 position)
    {
        Part("trunchi", cylinder, _night, null, position + new Vector3(0, 0.8f, 0), new Vector3(0.3f, 1.6f, 0.3f),
             new Color4(0.35f, 0.24f, 0.15f, 1.0f));
        Part("coroană", sphere, _night, null, position + new Vector3(0, 2.4f, 0), new Vector3(1.2f, 1.5f, 1.2f),
             new Color4(0.2f, 0.45f, 0.22f, 1.0f));
    }

    private SceneObject Part(string name, Mesh mesh, Material? material, SceneObject? parent,
                             Vector3 position, Vector3 scale, Color4 tint, Vector3 rotation = default)
    {
        SceneObject obj = AddObject(name, mesh, parent);
        obj.Material = material;
        obj.Transform.Position = position;
        obj.Transform.Scale = scale;
        obj.Transform.Rotation = rotation;
        obj.Tint = tint;
        return obj;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _time += dt;

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            _sequenceTime = 0.0f;
            Array.Fill(_lampStarted, false);
            ConsolePanel.PrintMessage(_lampsOn ? "felinarele se aprind" : "felinarele se sting");
        }
        _sequenceTime += dt;

        for (int i = 0; i < LampCount; i++)
        {
            if (!_lampStarted[i] && _sequenceTime >= i * LampDelay)
            {
                _lampTweens[i].GoTo(_lampsOn ? 1.0f : 0.0f, LampFade);
                _lampStarted[i] = true;
            }
            _lampTweens[i].Update(dt);

            float flicker = 1.0f + 0.06f * MathF.Sin(_time * (9.0f + 2.0f * i) + 1.3f * i)
                                         * MathF.Sin(_time * (4.3f + 1.1f * i));
            _lampPower[i] = _lampTweens[i].Scalar * flicker;

            float glow = 0.2f + 0.8f * _lampPower[i];
            _bulbs[i].Tint = new Color4(LampColor.X * glow, LampColor.Y * glow, LampColor.Z * glow, 1.0f);
        }

        if (input.WasPressed(ToggleFlashlight))
        {
            _flashlightOn = !_flashlightOn;
            _flashlight.GoTo(_flashlightOn ? 1.0f : 0.0f, FlashlightFade);
            ConsolePanel.PrintMessage(_flashlightOn ? "lanterna pornită" : "lanterna oprită");
        }
        _flashlight.Update(dt);

        UpdateLightUniforms();
    }

    private void UpdateLightUniforms()
    {
        _night.Uniforms.Set("uAmbient", Ambient);

        _night.Uniforms.Set("uMoonDir", MoonDir);
        _night.Uniforms.Set("uMoonColor", MoonColor);

        _night.Uniforms.Set("uLampColor", LampColor);
        for (int i = 0; i < LampCount; i++)
        {
            _night.Uniforms.Set($"uLampPos[{i}]", LampPositions[i]);
            _night.Uniforms.Set($"uLampPower[{i}]", _lampPower[i]);
        }

        _night.Uniforms.Set("uSpotPos", Camera.Position);
        _night.Uniforms.Set("uSpotDir", (Camera.Target - Camera.Position).Normalized());
        _night.Uniforms.Set("uSpotPower", _flashlight.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : direcția ({MoonDir.X:0.00}, {MoonDir.Y:0.00}, {MoonDir.Z:0.00}), " +
                     $"intensitatea {_night.Uniforms.Get<float>("uMoonStrength"):0.00}";
        yield return $"Felinare       : {(_lampsOn ? "aprinse" : "stinse")}, intensități " +
                     string.Join("  ", _lampPower.Select(v => v.ToString("0.00")));
        yield return $"Lanterna       : {(_flashlightOn ? "pornită" : "oprită")}, intensitatea {_flashlight.Scalar:0.00}, " +
                     $"conul {_night.Uniforms.Get<float>("uSpotAngle"):0}°";
    }
}