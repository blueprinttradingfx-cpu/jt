# Runtime

Unity-facing presentation and input adapters belong here. Keep `JT.Domain` free of Unity dependencies. Add a runtime assembly only after the Unity project baseline and package manifest are available, then implement the board coordinate adapter, board rendering, piece tray, and pointer/touch interaction against the actual installed package APIs.
