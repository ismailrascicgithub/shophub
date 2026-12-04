import { ServiceStatus } from '../features/system/ServiceStatus'
import './App.css'

function App() {
  return (
    <div className="app">
      <header className="header">
        <div className="header-content">
          <strong className="brand">ShopHub</strong>
          <span>Development</span>
        </div>
      </header>

      <main className="main-content">
        <section className="hero">
          <span className="eyebrow">
            DISTRIBUTED E-COMMERCE PLATFORM
          </span>

          <h1>Welcome to ShopHub.</h1>

          <p>
            A modern e-commerce platform built with
            .NET microservices and React.
          </p>

          <div className="technologies">
            {[
              '.NET 10',
              'React',
              'SQL Server',
              'RabbitMQ',
              'YARP',
              'Keycloak',
              'Grafana',
            ].map((technology) => (
              <span key={technology}>
                {technology}
              </span>
            ))}
          </div>
        </section>

        <ServiceStatus />
      </main>
    </div>
  )
}

export default App