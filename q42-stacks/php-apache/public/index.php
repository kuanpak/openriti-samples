<?php
// A Slim app with no tracing code, for proving that the platform adds tracing.
// Nothing in this file or in composer.json mentions OpenTelemetry: the extension
// is added to the pod at deploy time, and the SDK's Slim instrumentation hooks
// the request from outside. This file is unchanged by tracing.
//
// It is Slim because that is what the tracing agent instruments: with no code of
// the app's own, a PHP span comes from a framework or client the agent knows
// (Slim, Laravel, a PSR-15 handler, Guzzle), not from the language runtime.

use Psr\Http\Message\ResponseInterface as Response;
use Psr\Http\Message\ServerRequestInterface as Request;
use Slim\Factory\AppFactory;

require __DIR__ . '/../vendor/autoload.php';

$app = AppFactory::create();

$echo = function (Request $request, Response $response) {
    $body = [
        'message' => 'hello from Slim on PHP',
        'method' => $request->getMethod(),
        'path' => (string) $request->getUri()->getPath(),
        'php' => PHP_VERSION,
    ];
    $response->getBody()->write(json_encode($body));
    return $response->withHeader('Content-Type', 'application/json');
};

// Slim takes one pattern per route.
$app->get('/', $echo);
$app->get('/echo', $echo);

$app->run();
