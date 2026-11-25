using Mpft.ClinicSpace.Web.Enums;

namespace Mpft.ClinicSpace.Web.Dtos;

public sealed record SubmissionResult(int? RequestId, IReadOnlyList<SubmissionError> Errors);
