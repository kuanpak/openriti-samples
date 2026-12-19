# A Sinatra app with no tracing code, for proving that the platform adds tracing.
# Nothing in this file mentions OpenTelemetry: the agent is added to the pod at
# deploy time, and this file is unchanged.
#
# It is required by config.ru through Bundler (Bundler.require), which is what
# lets the agent install its Sinatra hook before the app's routes are defined.
require 'sinatra/base'
require 'json'

class Echo < Sinatra::Base
  # Sinatra 4 answers "Host not permitted" to any host it was not told about. The
  # app is served under whatever name the platform gives it, so it takes them all;
  # a real app names its own hosts here.
  set :host_authorization, permitted_hosts: []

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
