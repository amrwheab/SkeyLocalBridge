Place Stimulsoft report templates here as .mrt files (e.g. Receipt.mrt).

JSON binding
------------
The bridge writes the request "data" payload to a temporary JSON file and points every
StiJsonDatabase in the template at that file (PathData). Design reports with a JSON data
source, or the bridge registers a single database named "Data" if the template has none.

Images
------
Image components can use file names relative to the Images folder (StaticFiles/Images),
via Stimulsoft image path settings and the bridge's configured images root.
