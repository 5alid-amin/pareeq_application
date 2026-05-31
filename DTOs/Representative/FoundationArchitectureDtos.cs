using System.Collections.Generic;

namespace bareeq.DTOs.Representative
{
    public class FoundationArchitecturePageDto
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string SourceNote { get; set; } = string.Empty;
        public List<RoleSummaryDto> Roles { get; set; } = new List<RoleSummaryDto>();
        public List<WorkflowAreaSummaryDto> WorkflowAreas { get; set; } = new List<WorkflowAreaSummaryDto>();
        public List<DomainConceptDto> DomainConcepts { get; set; } = new List<DomainConceptDto>();
        public List<PhaseStatusDto> PhaseStatuses { get; set; } = new List<PhaseStatusDto>();
        public List<VerificationCheckDto> VerificationChecks { get; set; } = new List<VerificationCheckDto>();
    }

    public class RoleSummaryDto
    {
        public string Name { get; set; } = string.Empty;
        public string Responsibility { get; set; } = string.Empty;
        public string ScopeBoundary { get; set; } = string.Empty;
    }

    public class WorkflowAreaSummaryDto
    {
        public string Name { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string Phase { get; set; } = string.Empty;
        public bool Operational { get; set; }
        public string StatusNote { get; set; } = string.Empty;
    }

    public class DomainConceptDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string OwnedBy { get; set; } = string.Empty;
        public string PhaseUsage { get; set; } = string.Empty;
    }

    public class PhaseStatusDto
    {
        public int PhaseNumber { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<string> DependsOn { get; set; } = new List<string>();
    }

    public class VerificationCheckDto
    {
        public string Name { get; set; } = string.Empty;
        public string ExpectedOutcome { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
    }
}
