sandbox-planner = SS-N-40 | Sandbox mission planner
sandbox-mode-Active = IR+ARH+IOG
sandbox-mode-SemiActive = SARH+IOG
sandbox-mode-Passive = EM/HOJ
sandbox-mode-Cursor = SACLOS
sandbox-link = Radar link
sandbox-weave = Terminal weave
sandbox-loiter = Loiter
sandbox-tubes = LAUNCHERS
sandbox-tracks = TRACK ID
sandbox-any = Any
sandbox-company-any = Any company
sandbox-company-only = Only
sandbox-company-exclude = Exclude
sandbox-flights = IN FLIGHT
sandbox-group = Group
sandbox-launch = Launch salvo
sandbox-launch-confirm = Confirm launch
sandbox-mark = Aim point
sandbox-plot = Add waypoint
sandbox-center = Center
sandbox-undo = Undo
sandbox-retask = Upload plan
sandbox-hold = Stop
sandbox-resume = Resume
sandbox-attack = Attack
sandbox-destroy = Self-destruct
sandbox-destroy-confirm = Detonate now?
sandbox-ring = Rings: {$range}m
sandbox-position = {$x}, {$y} | {$range}m
sandbox-seconds = {$time}s
sandbox-tube = {$index} | {$round} {$time}
sandbox-round-Empty = EMPTY
sandbox-round-Legacy = 8K30 (GCS)
sandbox-round-BVK = BVK
sandbox-round-BVCM = BVCM
sandbox-round-Atlant = ATLANT
sandbox-locked = LOCK | {$name}
sandbox-track = {$name} | {$range}m
sandbox-flight = {$number} | {$round} | {$phase} | {$time}s
sandbox-telemetry = {$mode} {$target} | Decoys: {$decoys} | CPU: {$cost}
sandbox-processing = GUIDANCE CPU  {$used}/{$max}
sandbox-launch-load = Launch: +{$cost}
sandbox-upload-load = Upload: {$old} to {$cost}
sandbox-cost = {$cost} CPU per missile
sandbox-active-tooltip = { sandbox-cost }
    Uses its own radar and heat sensors to find targets.
    If chaff blinds it, it follows the target's last known course.
sandbox-semi-active-tooltip = { sandbox-cost }
    Tracks your ship's radar lock.
    If you lose the lock, it follows the target's last known course.
sandbox-passive-tooltip = { sandbox-cost }
    Homes in on active radar without triggering a missile warning.
    Switches to its own radar if the target goes quiet.
sandbox-cursor-tooltip = { sandbox-cost }
    Move your cursor over the scope to steer the selected flight.
    No radar lock needed.
sandbox-iff-cost = {$cost} CPU per missile. Unidentified ships are still valid targets.
sandbox-extras = Formation: +{$formation} CPU per missile. BVCM and ATLANT flares: +{$decoys} CPU each.
sandbox-no-servers = No Sandbox guidance servers online.
sandbox-insufficient = Not enough CPU. Drop a feature or bring another guidance server online.
sandbox-overload = Guidance overloaded! Newer flights lose guidance first.
sandbox-no-feed = No CPU
sandbox-phase-Cruise = Cruise
sandbox-phase-Route = Transit
sandbox-phase-Orbit = Loiter
sandbox-phase-Terminal = Terminal
sandbox-phase-Hold = Stopped
sandbox-phase-Inertial = Inertial
sandbox-offline = No fire control link.
sandbox-no-tubes = No powered Sandbox launchers connected.
sandbox-lost = Lost a selected track. Clear it or wait for contact.
sandbox-no-lock = SARH needs a radar lock from this ship's gunnery console.
sandbox-outside = Part of the flight plan is out of range.
