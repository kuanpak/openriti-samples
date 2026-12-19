<?php
// A PHP app with no tracing code, for proving that the platform adds tracing.
// Nothing in this file mentions OpenTelemetry: the extension is added to the pod
// at deploy time, and this file is unchanged.
header('Content-Type: application/json');
echo json_encode([
    'message' => 'hello from PHP',
    'method' => $_SERVER['REQUEST_METHOD'],
    'path' => parse_url($_SERVER['REQUEST_URI'], PHP_URL_PATH),
    'php' => PHP_VERSION,
]);
