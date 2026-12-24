## Make two stages fit over each other

![Matching connectors and balancers in overlapping blueprint stages](/content-images/f7eb24098b70588064f1b9914183389e9a66860a715ad8643f636ea87323ac2d/bdt-07.jpg)

*Capture both stages with **Normalize symmetric entities** enabled to avoid a conflict caused by two equivalent orientations.*

A connector rotated through 90° can look identical to the original and still prevent a paste over it. During capture, BDT gives supported symmetric connectors, balancers and lifts a consistent rotation and reflection. Their positions stay fixed and balancer priorities are preserved. Other layouts keep their original orientation.

**If the first item must leave through a particular output**, switch this off before capture. Place a test copy and watch which output gets the first item. The setting affects future captures only. The saved design works without BDT. See {{link:1529}} for lining the stages up.
