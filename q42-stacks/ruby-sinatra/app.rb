# A Sinatra app with no tracing code, for proving that the platform adds tracing.
# Nothing in this file mentions OpenTelemetry: the agent is added to the pod at
# deploy time, and this file is unchanged.
require 'sinatra/base'
require 'json'

class Echo < Sinatra::Base
  get(['/', '/echo']) do
    content_type :json
    JSON.generate(
      message: 'hello from Sinatra',
      method: request.request_method,
      path: request.path,
      ruby: RUBY_VERSION
    )
  end
end
