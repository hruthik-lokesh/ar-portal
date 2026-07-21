Excited to share ARPortal_Arena — an AR portal experience I built in Unity that lets you step inside an NBA arena from wherever you are.

Using AR Foundation and XR Interaction Toolkit, the app detects real-world surfaces, walks users through a guided scanning and placement flow, and spawns a portal on a detected plane. The magic happens through stencil-buffer shaders that reveal a 360° video inside an inverted sphere — with portal crossing detection to seamlessly toggle inside/outside visuals and spatial audio as you step through.

Here's what's powering it under the hood:
→ Plane detection + intuitive placement UI
→ Stencil-buffer shader pipeline for the portal reveal
→ Portal crossing detection with audio/visual state switching
→ Procedural portal frame generation
→ Shader reference inclusion for build compatibility
→ 360° video playback setup inside an inverted sphere

One honest challenge: free 8K 360° NBA arena footage doesn't exist, so I worked with the highest-quality footage available and customized it to fit the experience — resulting in a slightly softer environment. It's a real reminder that content availability can shape technical decisions just as much as the engineering itself.

The end result is a fully guided, end-to-end AR experience that transports users from their living room to courtside. 
