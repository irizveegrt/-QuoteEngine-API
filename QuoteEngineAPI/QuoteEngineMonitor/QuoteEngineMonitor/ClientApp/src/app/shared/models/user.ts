export class User {

  constructor(copyFrom: any) {
    if (copyFrom) {
      Object.assign(this, copyFrom);
    }
  }

  id = 0;
  name = "";
  email = "";
  firstName= "";
  grt0DomainLogin = '';
  inactiveDate = "";
  lastLogin = "";
  lastName = "";
  permissions: Array<string> = [];
  phone = "";
  roles: Array<UserRole> = [];
  systemID = "";
  title = "";
}

export class UserNotificationSetting {
  isNotificationOn = true;
  notificationDeliveryTypeID = 0;
  notificationRecordSubTypeID = 0;

  public static CreateUserNotificationSetting(recordSubTypeID: number, deliveryTypeID: number, isNotificationOn: boolean): UserNotificationSetting {
    const notification = new UserNotificationSetting();
    notification.notificationRecordSubTypeID = recordSubTypeID;
    notification.notificationDeliveryTypeID = deliveryTypeID;
    notification.isNotificationOn = isNotificationOn;
    return notification;
  }
}

export class UserRole {
  id = 0;
  name = "";
}
