"""A FastAPI app with no tracing code, for proving that the platform adds tracing.

Nothing in this file mentions OpenTelemetry. That is the point: when the
platform instruments this app, it does so from outside, and this file is
unchanged.
"""

import asyncio
import platform
import sys
import time

from fastapi import FastAPI, Request
from pydantic import BaseModel

app = FastAPI(title="FastAPI echo")


class Echo(BaseModel):
    message: str
    method: str
    path: str
    calls: int


async def count(end: int) -> int:
    """Do a little asynchronous work, so the request has a measurable duration."""
    total = 0
    for i in range(end):
        await asyncio.sleep(0)
        total += i
    return total


@app.get("/", response_model=Echo)
async def root(request: Request) -> Echo:
    started = time.perf_counter()
    calls = await count(20000)
    return Echo(
        message="hello from FastAPI",
        method=request.method,
        path=request.url.path,
        calls=calls,
    )


@app.get("/echo", response_model=Echo)
async def echo(message: str, request: Request) -> Echo:
    calls = await count(20000)
    return Echo(message=message, method=request.method, path=request.url.path, calls=calls)


@app.get("/healthz")
async def healthz() -> dict[str, str]:
    return {"status": "ok", "python": platform.python_version(), "executable": sys.executable}
