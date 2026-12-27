namespace PRLab.ApiClient.Management;

public partial class MovementPutDTO
{
    internal bool ClearsTechnique { get; private set; }
    internal bool ClearsPrimaryPattern { get; private set; }

    /// <summary>Sends an explicit null to clear the existing movement technique.</summary>
    public void ClearTechnique()
    {
        Technique = null;
        ClearsTechnique = true;
    }

    public void ClearPrimaryPattern()
    {
        PrimaryPattern = null;
        ClearsPrimaryPattern = true;
    }
}

public partial class ExerciseStepPutDTO
{
    internal bool ClearsExecutionDetails { get; private set; }
    internal bool ClearsSideExecution { get; private set; }

    public void ClearSideExecution()
    {
        SideExecution = null;
        ClearsSideExecution = true;
    }

    /// <summary>Sends an explicit null to clear the existing execution details.</summary>
    public void ClearExecutionDetails()
    {
        ExecutionDetails = null;
        ClearsExecutionDetails = true;
    }
}

public partial class WorkoutPutDTO
{
    internal bool ClearsDescription { get; private set; }
    internal bool ClearsEstimatedDuration { get; private set; }

    public void ClearDescription()
    {
        Description = null;
        ClearsDescription = true;
    }

    public void ClearEstimatedDuration()
    {
        EstimatedDuration = null;
        ClearsEstimatedDuration = true;
    }
}
