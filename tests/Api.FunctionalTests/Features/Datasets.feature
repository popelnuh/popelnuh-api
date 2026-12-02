Feature: Datasets API
  As an API consumer
  I want dataset endpoints to return the documented response
  So that I can safely consume the API

  Scenario: Listing datasets returns valid JSON
    Given I send a GET request to "/api/datasets"
    Then the response status code should be 200
    And the response Content-Type should be "application/json"
    And the response should match schema "datasets.schema.json"

  Scenario: An unknown route returns not found
    Given I send a GET request to "/api/route-that-does-not-exist"
    Then the response status code should be 404
