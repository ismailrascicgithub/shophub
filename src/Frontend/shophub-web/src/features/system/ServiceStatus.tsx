import { useState } from 'react'
import {
  getServiceStatus,
  type ServiceName,
} from '../../api/gateway'

type Status =
  | 'unknown'
  | 'checking'
  | 'online'
  | 'offline'

interface ServiceState {
  name: ServiceName
  label: string
  status: Status
}

const initialServices: ServiceState[] = [
  {
    name: 'identity',
    label: 'Identity',
    status: 'unknown',
  },
  {
    name: 'catalog',
    label: 'Catalog',
    status: 'unknown',
  },
  {
    name: 'basket',
    label: 'Basket',
    status: 'unknown',
  },
  {
    name: 'inventory',
    label: 'Inventory',
    status: 'unknown',
  },
  {
    name: 'order',
    label: 'Order',
    status: 'unknown',
  },
  {
    name: 'payment',
    label: 'Payment',
    status: 'unknown',
  },
]

export function ServiceStatus() {
  const [services, setServices] = useState(initialServices)
  const [loading, setLoading] = useState(false)

  async function checkServices() {
    setLoading(true)

    setServices(
      initialServices.map((service) => ({
        ...service,
        status: 'checking',
      })),
    )

    try {
      const results = await Promise.all(
        initialServices.map(
          async (service): Promise<ServiceState> => {
            try {
              const response = await getServiceStatus(
                service.name,
              )

              return {
                ...service,
                status:
                  response.status === 'Running' &&
                  response.service === `ShopHub.${service.label}`
                    ? 'online'
                    : 'offline',
              }
            } catch {
              return {
                ...service,
                status: 'offline',
              }
            }
          },
        ),
      )

      setServices(results)
    } finally {
      setLoading(false)
    }
  }

  const onlineCount = services.filter(
    (service) => service.status === 'online',
  ).length

  return (
    <section className="system-section">
      <div className="section-header">
        <div>
          <h2>Backend Services</h2>
          <p>{onlineCount} of 6 services available</p>
        </div>

        <button
          onClick={() => void checkServices()}
          disabled={loading}
        >
          {loading ? 'Checking...' : 'Check services'}
        </button>
      </div>

      <div className="services-grid" aria-live="polite">
        {services.map((service) => (
          <article
            className="service-card"
            key={service.name}
          >
            <div>
              <h3>{service.label} Service</h3>
              <p>ShopHub.{service.label}</p>
            </div>

            <span className={`status ${service.status}`}>
              {service.status}
            </span>
          </article>
        ))}
      </div>
    </section>
  )
}