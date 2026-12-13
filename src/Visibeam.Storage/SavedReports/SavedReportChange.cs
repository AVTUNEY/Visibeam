using Visibeam.Storage.Configuration;

namespace Visibeam.Storage.SavedReports;

public sealed record SavedReportChange(SavedReport? Report, SavedReportProblem Problem);
