using System.Text.Json.Serialization;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

[JsonDerivedType(typeof(WorkoutWorkSemantic), "work")]
[JsonDerivedType(typeof(WorkoutLoadSemantic), "load")]
[JsonDerivedType(typeof(WorkoutRestSemantic), "rest")]
[JsonDerivedType(typeof(WorkoutTimeCapSemantic), "timeCap")]
[JsonDerivedType(typeof(WorkoutWorkWindowSemantic), "workWindow")]
[JsonDerivedType(typeof(WorkoutInstructionSemantic), "instruction")]
[JsonDerivedType(typeof(WorkoutTechniqueSemantic), "technique")]
[JsonDerivedType(typeof(WorkoutAssistanceSemantic), "assistance")]
[JsonDerivedType(typeof(WorkoutMovementQualitySemantic), "movementQuality")]
[JsonDerivedType(typeof(WorkoutEquipmentSemantic), "equipment")]
[JsonDerivedType(typeof(WorkoutEquipmentQuantitySemantic), "equipmentQuantity")]
[JsonDerivedType(typeof(WorkoutEquipmentHeightSemantic), "equipmentHeight")]
[JsonDerivedType(typeof(WorkoutEquipmentUnitSemantic), "equipmentUnit")]
[JsonDerivedType(typeof(WorkoutAddedLoadSemantic), "addedLoad")]
[JsonDerivedType(typeof(WorkoutDistanceUnitSemantic), "distanceUnit")]
[JsonDerivedType(typeof(WorkoutPauseSemantic), "pause")]
[JsonDerivedType(typeof(WorkoutSetCadenceSemantic), "setCadence")]
[JsonDerivedType(typeof(WorkoutCalorieRateSemantic), "calorieRate")]
[JsonDerivedType(typeof(WorkoutSelfPacedSemantic), "selfPaced")]
[JsonDerivedType(typeof(WorkoutHoldSemantic), "hold")]
[JsonDerivedType(typeof(WorkoutBlockTypeSemantic), "blockType")]
[JsonDerivedType(typeof(WorkoutIntensitySemantic), "intensity")]
[JsonDerivedType(typeof(WorkoutDynamicExecutionSemantic), "dynamicExecution")]
[JsonDerivedType(typeof(WorkoutStationaryExecutionSemantic), "stationaryExecution")]
public abstract record WorkoutImportSemanticItem(WorkoutSemanticOrigin Origin);
