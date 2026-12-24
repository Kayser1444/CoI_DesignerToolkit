## Simulate a smaller supply

![The Pipe III inspector showing a limit of 250 items per minute](/content-images/3c7fcc5e2f8be169983fe84593837a486122ed57a56934c5656c8a9935371243/bdt-19.jpg)

In **Sandbox**, select the input transport and open **Throughput**. Enable **Limit throughput** and enter a rate in items per minute. For example, feed a line designed for 60 items/min at 45. Let it run long enough for the initial buffer to drain before checking the output.

Compare the input and output over the same interval with {{link:1531}}. Clear the limit and repeat to see whether the bottleneck moves.

Limits stay with individual entities in this world. They do not travel with a blueprint. If the design depends on a particular feed rate, include it in the description.
