using System;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Tracks monotonic 0.0–1.0 progress across the full Create a character pipeline:
    /// clone + SWF rewrite + patches + costumes/announcer (0%–45%),
    /// followed by concurrent FLA export (45% → +27.5%) and SSF2 soft extract (+27.5% → 100%).
    /// Thread-safe because FLA export and soft extract report concurrently from worker threads.
    /// </summary>
    public sealed class CharacterCreateProgressTracker
    {
        private readonly object _gate = new();
        private readonly Action<string, double> _sink;
        private double _cloneFraction;
        private double _flaFraction;
        private double _extractFraction;
        private double _emittedFraction;
        private bool _inParallelPhase;
        private bool _flaDone;
        private bool _extractDone;
        private string _lastLabel = "Creating character…";

        public CharacterCreateProgressTracker(Action<string, double> sink)
        {
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        }

        public double CurrentFraction
        {
            get { lock (_gate) return _emittedFraction; }
        }

        public string CurrentLabel
        {
            get { lock (_gate) return _lastLabel; }
        }

        public void ReportCloneMessage(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var m = message.Trim();
            double? target = null;
            string? label = null;

            if (m.StartsWith("Loading roster", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.06;
                label = "Loading roster…";
            }
            else if (m.StartsWith("Renaming ", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.14;
                label = "Preparing character clone…";
            }
            else if (m.StartsWith("Preparing work copy", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.18;
                label = "Preparing fighter SWF…";
            }
            else if (m.StartsWith("Dumping identifiers", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Converting SWF", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.25;
                label = "Reading SWF symbols…";
            }
            else if (m.StartsWith("Plan dumped", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Building replacement plan", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Plan built", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.34;
                label = "Planning symbol renames…";
            }
            else if (m.StartsWith("Replacement plan ready", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Rewriting SWF identifiers", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Rewriting identifiers", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.44;
                label = "Rewriting SWF identifiers…";
            }
            else if (m.StartsWith("In-memory rewrite done", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Identifier rewrite done", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Converting XML", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.58;
                label = "Finalizing fighter SWF…";
            }
            else if (m.StartsWith("Untyping ", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.65;
                label = "Cleaning Flash timeline types…";
            }
            else if (m.StartsWith("Copying expansion template", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.72;
                label = "Creating character folder…";
            }
            else if (m.StartsWith("Turned off bitmap smoothing", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.78;
                label = "Patching fighter SWF…";
            }
            else if (m.Contains("SSF2API", StringComparison.OrdinalIgnoreCase)
                     || m.Contains("site-lock", StringComparison.OrdinalIgnoreCase)
                     || m.Contains("SSF2Event", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.86;
                label = "Patching fighter scripts…";
            }
            else if (m.StartsWith("Writing costumes.json", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.92;
                label = "Writing costumes and announcer…";
            }
            else if (m.Equals("Done.", StringComparison.OrdinalIgnoreCase))
            {
                target = 1.0;
                label = "Character files ready…";
            }

            lock (_gate)
            {
                if (target.HasValue && target.Value > _cloneFraction)
                    _cloneFraction = target.Value;
                else if (_cloneFraction < 0.96)
                    _cloneFraction = Math.Min(0.96, _cloneFraction + 0.015);
                if (!string.IsNullOrWhiteSpace(label))
                    _lastLabel = label!;
                EmitLocked();
            }
        }

        public void BeginParallelPhase()
        {
            lock (_gate)
            {
                _cloneFraction = 1.0;
                _inParallelPhase = true;
                _lastLabel = "Exporting FLA and extracting portraits…";
                EmitLocked();
            }
        }

        public void ReportFlaMessage(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var m = message.Trim();
            double? target = null;

            if (m.StartsWith("Exporting FLA", StringComparison.OrdinalIgnoreCase))
                target = 0.06;
            else if (m.StartsWith("FLA: FFDec export starting", StringComparison.OrdinalIgnoreCase))
                target = 0.16;
            else if (m.StartsWith("FLA: FFDec done", StringComparison.OrdinalIgnoreCase))
                target = 0.56;
            else if (m.StartsWith("FLA: splicing WAV", StringComparison.OrdinalIgnoreCase))
                target = 0.72;
            else if (m.StartsWith("FLA done", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("FLA export done", StringComparison.OrdinalIgnoreCase))
                target = 1.0;

            lock (_gate)
            {
                _inParallelPhase = true;
                if (target.HasValue && target.Value > _flaFraction)
                    _flaFraction = target.Value;
                else if (_flaFraction < 0.95)
                    _flaFraction = Math.Min(0.95, _flaFraction + 0.04);
                UpdateParallelLabelLocked();
                EmitLocked();
            }
        }

        public void MarkFlaComplete()
        {
            lock (_gate)
            {
                _inParallelPhase = true;
                _flaFraction = 1.0;
                _flaDone = true;
                UpdateParallelLabelLocked();
                EmitLocked();
            }
        }

        public void ReportExtractMessage(string? message, double? softExtractFraction = null)
        {
            if (string.IsNullOrWhiteSpace(message) && !softExtractFraction.HasValue)
                return;

            var m = (message ?? "").Trim();
            double? target = null;

            if (softExtractFraction is double sf)
            {
                target = 0.50 + Math.Clamp(sf, 0, 1) * 0.42;
            }
            else if (m.StartsWith("Checking expansion SWFs", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.10;
            }
            else if (m.StartsWith("Starting SSF2 for soft extract", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.20;
            }
            else if (m.StartsWith("SSF2 started", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Starting preview bake", StringComparison.OrdinalIgnoreCase)
                     || m.StartsWith("Waiting for SSF2 soft extract", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.28;
            }
            else if (m.StartsWith("CSS portraits 0/", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.62;
            }
            else if (m.StartsWith("CSS portraits ", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.84;
            }
            else if (m.StartsWith("Finishing preview bake", StringComparison.OrdinalIgnoreCase))
            {
                target = 0.92;
            }
            else if (m.StartsWith("CSS art and stage previews ready", StringComparison.OrdinalIgnoreCase))
            {
                target = 1.0;
            }

            lock (_gate)
            {
                _inParallelPhase = true;
                if (target.HasValue && target.Value > _extractFraction)
                    _extractFraction = target.Value;
                else if (_extractFraction < 0.50 && m.StartsWith("Waiting for SSF2", StringComparison.OrdinalIgnoreCase))
                    _extractFraction = Math.Min(0.50, _extractFraction + 0.015);
                else if (_extractFraction < 0.50 && m.StartsWith("Starting preview bake", StringComparison.OrdinalIgnoreCase))
                    _extractFraction = Math.Min(0.50, _extractFraction + 0.015);
                UpdateParallelLabelLocked();
                EmitLocked();
            }
        }

        public void MarkExtractComplete()
        {
            lock (_gate)
            {
                _inParallelPhase = true;
                _extractFraction = 1.0;
                _extractDone = true;
                UpdateParallelLabelLocked();
                EmitLocked();
            }
        }

        public void Complete()
        {
            lock (_gate)
            {
                _cloneFraction = 1.0;
                _flaFraction = 1.0;
                _extractFraction = 1.0;
                _flaDone = true;
                _extractDone = true;
                _emittedFraction = 1.0;
                _lastLabel = "Character created!";
                _sink(_lastLabel, 1.0);
            }
        }

        private void UpdateParallelLabelLocked()
        {
            if (_flaDone && _extractDone)
                _lastLabel = "Finishing up…";
            else if (_flaDone)
                _lastLabel = "Extracting CSS portraits and assets…";
            else if (_extractDone)
                _lastLabel = "Exporting editable FLA…";
            else
                _lastLabel = "Exporting FLA and extracting portraits…";
        }

        private void EmitLocked()
        {
            var raw = _inParallelPhase
                ? 0.45 + 0.275 * _flaFraction + 0.275 * _extractFraction
                : 0.45 * _cloneFraction;
            raw = Math.Clamp(raw, 0.0, 0.99);
            if (raw > _emittedFraction)
                _emittedFraction = raw;
            _sink(_lastLabel, _emittedFraction);
        }
    }
}
