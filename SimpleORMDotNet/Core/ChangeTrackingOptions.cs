using System;

namespace SimpleORMDotNet.Core;

/// <summary>
/// Configuration options for change tracking behavior.
/// </summary>
public class ChangeTrackingOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether changes are automatically detected during <see cref="ChangeTracker.DetectChanges"/>.
    /// Default is <c>true</c>.
    /// </summary>
    public bool AutoDetectChanges { get; set; } = true;

    /// <summary>
    /// Gets or sets the mode used for detecting changes.
    /// </summary>
    public ChangeDetectionMode DetectionMode { get; set; } = ChangeDetectionMode.OnSave;

    /// <summary>
    /// Gets or sets a value indicating whether all properties are tracked for changes.
    /// If <c>false</c>, only properties marked with <see cref="Attributes.TrackedAttribute"/> are tracked.
    /// Default is <c>true</c>.
    /// </summary>
    public bool TrackAllProperties { get; set; } = true;

    /// <summary>
    /// Gets or sets an array of property names to exclude from change tracking.
    /// Only applicable when <see cref="TrackAllProperties"/> is <c>true</c>.
    /// </summary>
    public string[]? ExcludedProperties { get; set; }
}

/// <summary>
/// Specifies when change detection occurs.
/// </summary>
public enum ChangeDetectionMode
{
    /// <summary>
    /// Changes are detected only during <see cref="ChangeTracker.DetectChanges"/> calls, typically before saving.
    /// </summary>
    OnSave,

    /// <summary>
    /// Changes are detected immediately when a property is set (requires property interception).
    /// Not yet implemented.
    /// </summary>
    Immediate,

    /// <summary>
    /// Automatic detection is disabled; changes are only detected when <see cref="ChangeTracker.DetectChanges"/> is called manually.
    /// </summary>
    Manual
}