// An Express app with no tracing code, for proving that the platform adds tracing.
// Nothing in this file mentions OpenTelemetry: the agent is added to the pod at
// deploy time, and this file is unchanged.
const express = require('express');

const app = express();
const port = process.env.PORT || 8080;

app.get(['/', '/echo'], (req, res) => {
  res.json({
    message: 'hello from Express',
    method: req.method,
    path: req.path,
    node: process.version,
  });
});

app.listen(port, () => {
  console.log(`listening on ${port}`);
});
