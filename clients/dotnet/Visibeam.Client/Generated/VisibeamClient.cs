namespace Visibeam.Client;

public sealed class VisibeamClient
{
    public VisibeamClient(HttpClient http, VisibeamClientOptions options)
    {
        var connection = new ApiConnection(http, options);
        Alerts = new(connection);
        Boards = new(connection);
        Cohorts = new(connection);
        Errors = new(connection);
        Events = new(connection);
        Funnels = new(connection);
        Goals = new(connection);
        LinksPixels = new(connection);
        Notes = new(connection);
        ReplaysHeatmaps = new(connection);
        Reports = new(connection);
        Revenue = new(connection);
        Schedules = new(connection);
        Segments = new(connection);
        Sessions = new(connection);
        Shares = new(connection);
        Sites = new(connection);
        Vitals = new(connection);
        Workspaces = new(connection);
    }

    public AlertsApi Alerts { get; }

    public BoardsApi Boards { get; }

    public CohortsApi Cohorts { get; }

    public ErrorsApi Errors { get; }

    public EventsApi Events { get; }

    public FunnelsApi Funnels { get; }

    public GoalsApi Goals { get; }

    public LinksPixelsApi LinksPixels { get; }

    public NotesApi Notes { get; }

    public ReplaysHeatmapsApi ReplaysHeatmaps { get; }

    public ReportsApi Reports { get; }

    public RevenueApi Revenue { get; }

    public SchedulesApi Schedules { get; }

    public SegmentsApi Segments { get; }

    public SessionsApi Sessions { get; }

    public SharesApi Shares { get; }

    public SitesApi Sites { get; }

    public VitalsApi Vitals { get; }

    public WorkspacesApi Workspaces { get; }
}
