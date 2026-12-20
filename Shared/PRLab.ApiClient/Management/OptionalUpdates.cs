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

    /// <summary>Sends an explicit null to clear the existing execution details.</summary>
    public void ClearExecutionDetails()
    {
        ExecutionDetails = null;
        ClearsExecutionDetails = true;
    }
}
