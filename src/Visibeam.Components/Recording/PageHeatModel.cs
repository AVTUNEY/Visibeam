namespace Visibeam.Components.Recording;

public sealed record PageHeatModel(
    string Source, int Width, int Height, int Columns, int Rows, IReadOnlyList<HeatSpotModel> Spots, IReadOnlyList<HeatBandModel> Bands)
{
    public object ToScript(string ready, string failed) =>
        new { Source, View = new { Width, Height, Columns, Rows, Spots, Bands }, Words = new { Ready = ready, Failed = failed } };
}
